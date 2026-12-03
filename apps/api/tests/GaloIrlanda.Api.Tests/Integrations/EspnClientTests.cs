using System.Net;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Espn;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Tests.Integrations;

public sealed class EspnClientTests
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Event(
        string id, string date, string home, string away, string homeId, string awayId,
        string status = "STATUS_SCHEDULED", string state = "pre", bool completed = false, bool timeValid = true,
        string season = "Semifinals") => $$$"""
        {"id":"{{{id}}}","date":"{{{date}}}","timeValid":{{{timeValid.ToString().ToLowerInvariant()}}},
         "seasonType":{"name":"{{{season}}}"},
         "competitions":[{"competitors":[
            {"id":"{{{homeId}}}","homeAway":"home","team":{"displayName":"{{{home}}}"}},
            {"id":"{{{awayId}}}","homeAway":"away","team":{"displayName":"{{{away}}}"}}],
          "status":{"type":{"name":"{{{status}}}","state":"{{{state}}}","completed":{{{completed.ToString().ToLowerInvariant()}}} } } }]}
        """;

    private static string Schedule(params string[] events) => $$"""{"events":[{{string.Join(",", events)}}]}""";

    private static readonly string Season = Schedule(
        Event("1", "2026-11-29T22:30Z", "Atlético-MG", "Vasco da Gama", "7632", "100",
            "STATUS_FULL_TIME", "post", true),
        Event("2", "2026-12-03T00:30Z", "Bahia", "Atlético-MG", "200", "7632"),
        Event("3", "2026-12-05T20:00Z", "Atlético-MG", "Santos", "7632", "300", timeValid: false),
        Event("4", "2026-12-08T20:00Z", "Atlético-MG", "Fluminense", "7632", "400", "STATUS_POSTPONED"),
        Event("5", "2026-12-09T20:00Z", "Atlético-MG", "Botafogo", "7632", "500", "STATUS_CANCELED"));

    private static readonly string Upcoming = Schedule(
        Event("2", "2026-12-03T01:00Z", "Bahia", "Atlético-MG", "200", "7632"),
        Event("6", "2027-01-06T23:00Z", "Itabirito", "Atlético-MG", "600", "7632", season: "Regular Season"));

    private sealed class StubHandler(params Func<HttpRequestMessage, HttpResponseMessage>[] replies) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!);
            var reply = replies[Math.Min(Requests.Count, replies.Length) - 1];
            return Task.FromResult(reply(request));
        }
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static EspnClient NewClient(StubHandler handler, int maxAttempts = 3) =>
        new(new HttpClient(handler),
            Options.Create(new EspnOptions { MinIntervalMs = 0, MaxAttempts = maxAttempts }),
            TimeProvider.System, NullLogger<EspnClient>.Instance);

    [Fact]
    public async Task Merges_the_season_with_the_upcoming_games_and_maps_each_game()
    {
        var handler = new StubHandler(_ => Json(Season), _ => Json(Upcoming));

        var fixtures = await NewClient(handler).GetCompetitionAsync("bra.1", Ct);

        Assert.Equal(["espn:1", "espn:2", "espn:4", "espn:5", "espn:6"], fixtures.Select(f => f.ExternalId));
        Assert.Equal(("Vasco da Gama", true, FixtureStatus.Finished), (fixtures[0].Opponent, fixtures[0].IsHome, fixtures[0].Status));
        Assert.Equal(("Bahia", false, FixtureStatus.Scheduled), (fixtures[1].Opponent, fixtures[1].IsHome, fixtures[1].Status));
        Assert.Equal(FixtureStatus.Postponed, fixtures[2].Status);
        Assert.Equal(FixtureStatus.Cancelled, fixtures[3].Status);
        Assert.Equal(new DateTimeOffset(2027, 1, 6, 23, 0, 0, TimeSpan.Zero), fixtures[4].StartsAt);
    }

    [Fact]
    public async Task The_game_in_both_answers_comes_once_with_the_latest_kickoff()
    {
        var handler = new StubHandler(_ => Json(Season), _ => Json(Upcoming));

        var fixtures = await NewClient(handler).GetCompetitionAsync("bra.1", Ct);

        var bahia = Assert.Single(fixtures, f => f.ExternalId == "espn:2");
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 1, 0, 0, TimeSpan.Zero), bahia.StartsAt);
    }

    [Fact]
    public async Task Skips_games_without_a_confirmed_time()
    {
        var handler = new StubHandler(_ => Json(Season), _ => Json(Schedule()));

        var fixtures = await NewClient(handler).GetCompetitionAsync("bra.1", Ct);

        Assert.DoesNotContain(fixtures, f => f.ExternalId == "espn:3");
    }

    [Fact]
    public async Task Asks_the_season_schedule_and_then_the_upcoming_games_of_the_team()
    {
        var handler = new StubHandler(_ => Json(Schedule()));

        await NewClient(handler).GetCompetitionAsync("bra.camp.mineiro", Ct);

        Assert.Equal(
            ["/apis/site/v2/sports/soccer/bra.camp.mineiro/teams/7632/schedule",
             "/apis/site/v2/sports/soccer/bra.camp.mineiro/teams/7632/schedule"],
            handler.Requests.Select(r => r.AbsolutePath));
        Assert.Equal(["", "?fixture=true"], handler.Requests.Select(r => r.Query));
    }

    [Theory]
    [InlineData("Fifth Round", "Quinta fase")]
    [InlineData("Group Stage", "Fase de grupos")]
    [InlineData("Quarterfinals", "Quartas de final")]
    [InlineData("Semifinals", "Semifinal")]
    [InlineData("Playoffs - Semifinals", "Semifinal")]
    [InlineData("Regular Season", "Fase de classificação")]
    [InlineData("Knockout Round Playoffs", "Knockout Round Playoffs")]
    public void Translates_the_phase_names_it_knows_and_keeps_the_rest(string raw, string expected) =>
        Assert.Equal(expected, EspnClient.RoundName(raw));

    [Fact]
    public async Task Retries_after_a_429()
    {
        var tooMany = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Headers = { RetryAfter = new(TimeSpan.Zero) },
        };
        var handler = new StubHandler(_ => tooMany, _ => Json(Season), _ => Json(Schedule()));

        var fixtures = await NewClient(handler).GetCompetitionAsync("bra.1", Ct);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal(4, fixtures.Count);
    }

    [Fact]
    public async Task Gives_up_after_the_last_attempt()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Headers = { RetryAfter = new(TimeSpan.Zero) },
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => NewClient(handler, maxAttempts: 2).GetCompetitionAsync("bra.1", Ct));

        Assert.Equal(2, handler.Requests.Count);
    }
}
