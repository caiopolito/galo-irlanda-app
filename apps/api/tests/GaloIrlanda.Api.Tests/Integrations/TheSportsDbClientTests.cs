using System.Net;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.TheSportsDb;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Tests.Integrations;

public sealed class TheSportsDbClientTests
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Round38 = """
        {"events":[
          {"idEvent":"10","strTimestamp":"2026-12-03T00:30:00","idHomeTeam":"900","idAwayTeam":"134299",
           "strHomeTeam":"Bahia","strAwayTeam":"Atlético Mineiro","intRound":"38","strStatus":"NS","strPostponed":"no"},
          {"idEvent":"11","strTimestamp":"2026-12-03T00:30:00","idHomeTeam":"134299","idAwayTeam":"901",
           "strHomeTeam":"Atlético Mineiro","strAwayTeam":"Vasco","intRound":"38","strStatus":"PEN","strPostponed":"no"},
          {"idEvent":"12","strTimestamp":"2026-12-03T00:30:00","idHomeTeam":"902","idAwayTeam":"903",
           "strHomeTeam":"Palmeiras","strAwayTeam":"Coritiba","intRound":"38","strStatus":"NS","strPostponed":"no"},
          {"idEvent":"13","strTimestamp":null,"idHomeTeam":"134299","idAwayTeam":"904",
           "strHomeTeam":"Atlético Mineiro","strAwayTeam":"Santos","intRound":"38","strStatus":"NS","strPostponed":"no"},
          {"idEvent":"14","strTimestamp":"2026-12-05T20:00:00","idHomeTeam":"134299","idAwayTeam":"905",
           "strHomeTeam":"Atlético Mineiro","strAwayTeam":"Fluminense","intRound":"38","strStatus":"PST","strPostponed":"yes"}
        ]}
        """;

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

    private static TheSportsDbClient NewClient(StubHandler handler) =>
        new(new HttpClient(handler),
            Options.Create(new TheSportsDbOptions { ApiKey = "chave", MinIntervalMs = 0 }),
            TimeProvider.System, NullLogger<TheSportsDbClient>.Instance);

    [Fact]
    public async Task Keeps_only_atletico_games_with_a_kickoff_and_maps_home_away_and_status()
    {
        var handler = new StubHandler(_ => Json(Round38));

        var fixtures = await NewClient(handler).GetRoundAsync(4351, 2026, "38", Ct);

        Assert.Equal(["tsdb:10", "tsdb:11", "tsdb:14"], fixtures.Select(f => f.ExternalId));
        Assert.Equal(("Bahia", false, FixtureStatus.Scheduled), (fixtures[0].Opponent, fixtures[0].IsHome, fixtures[0].Status));
        Assert.Equal(("Vasco", true, FixtureStatus.Finished), (fixtures[1].Opponent, fixtures[1].IsHome, fixtures[1].Status));
        Assert.Equal(FixtureStatus.Postponed, fixtures[2].Status);
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 0, 30, 0, TimeSpan.Zero), fixtures[0].StartsAt);
        Assert.Equal("/api/v1/json/chave/eventsround.php", handler.Requests[0].AbsolutePath);
        Assert.Equal("?id=4351&r=38&s=2026", handler.Requests[0].Query);
    }

    [Fact]
    public async Task Round_without_events_is_empty()
    {
        var fixtures = await NewClient(new StubHandler(_ => Json("""{"events":null}"""))).GetRoundAsync(4351, 2026, "1", Ct);

        Assert.Empty(fixtures);
    }

    [Fact]
    public async Task Waits_and_retries_after_a_429()
    {
        var tooMany = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        tooMany.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero);
        var handler = new StubHandler(_ => tooMany, _ => Json(Round38));

        var fixtures = await NewClient(handler).GetRoundAsync(4351, 2026, "38", Ct);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(3, fixtures.Count);
    }

    [Fact]
    public async Task Gives_up_after_the_last_attempt()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { RetryAfter = new(TimeSpan.Zero) } });
        var client = new TheSportsDbClient(new HttpClient(handler),
            Options.Create(new TheSportsDbOptions { MinIntervalMs = 0, MaxAttempts = 2 }),
            TimeProvider.System, NullLogger<TheSportsDbClient>.Instance);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetRoundAsync(4351, 2026, "38", Ct));

        Assert.Equal(2, handler.Requests.Count);
    }
}
