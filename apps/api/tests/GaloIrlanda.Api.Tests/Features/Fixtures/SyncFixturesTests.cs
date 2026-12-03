using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Fixtures;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Fixtures;

public sealed class SyncFixturesTests(ApiFactory api) : IAsyncLifetime
{
    private const string SerieA = "bra.1";
    private const string CopaDoBrasil = "bra.copa_do_brazil";
    private const string Mineiro = "bra.camp.mineiro";
    private static readonly DateTimeOffset Kickoff = new(2026, 11, 8, 0, 30, 0, TimeSpan.Zero);
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>O que o workflow entrega: por competição, a temporada e (opcional) os próximos jogos.</summary>
    private sealed record Sent(string Slug, params string[] Schedules);

    private static Sent Season(string slug, params string[] games) => new(slug, EspnJson.Schedule(games));

    private HttpClient InternalClient()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(InternalSecretFilter.HeaderName, "segredo-de-teste");
        return client;
    }

    private async Task<HttpResponseMessage> PostSyncAsync(params Sent[] sent)
    {
        var body = new
        {
            competitions = sent.Select(s => new { slug = s.Slug, schedules = s.Schedules.Select(x => JsonDocument.Parse(x).RootElement) }),
        };
        return await InternalClient().PostAsJsonAsync("/internal/fixtures/sync", body, Ct);
    }

    /// <summary>Entrega todas as competições ligadas (as que o teste não citou vão vazias).</summary>
    private async Task<SyncFixtures.Response> SyncAsync(params Sent[] sent)
    {
        string[] enabled = [SerieA, CopaDoBrasil, "conmebol.sudamericana", Mineiro];
        var all = enabled.Select(slug => sent.FirstOrDefault(s => s.Slug == slug) ?? Season(slug)).ToArray();
        var response = await PostSyncAsync(all);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SyncFixtures.Response>(Json.Options, Ct))!;
    }

    private static void AssertCounts(
        SyncFixtures.Response result, int fetched, int created, int updated, int eventsUpdated)
    {
        Assert.Equal((fetched, created, updated, eventsUpdated),
            (result.Fetched, result.Created, result.Updated, result.EventsUpdated));
        Assert.Empty(result.FailedCompetitions);
    }

    private async Task<Event> SeedLinkedEventAsync(Fixture fixture, EventStatus status = EventStatus.Scheduled) =>
        await api.SeedAsync(new Event
        {
            Slug = $"galo-x-{Guid.NewGuid():N}",
            Kind = EventKind.Match,
            Title = "Atlético x Bahia",
            Opponent = fixture.Opponent,
            Competition = fixture.Competition,
            StartsAt = fixture.StartsAt,
            CityCode = "DUB",
            VenueNote = "Pub parceiro",
            Status = status,
            FixtureId = fixture.Id,
        });

    [Fact]
    public async Task Sync_without_secret_is_unauthorized()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/internal/fixtures/sync", new { competitions = Array.Empty<object>() }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Sources_lists_the_enabled_competitions_with_the_urls_to_fetch()
    {
        var sources = (await InternalClient().GetFromJsonAsync<ListFixtureSources.Response>(
            "/internal/fixtures/sources", Json.Options, Ct))!;

        Assert.Equal(["bra.1", "bra.copa_do_brazil", "conmebol.sudamericana", "bra.camp.mineiro"],
            sources.Competitions.Select(c => c.Slug)); // Libertadores desligada
        var mineiro = sources.Competitions.Single(c => c.Slug == Mineiro);
        Assert.Equal("Campeonato Mineiro", mineiro.Name);
        Assert.Equal(
            ["https://site.api.espn.com/apis/site/v2/sports/soccer/bra.camp.mineiro/teams/7632/schedule",
             "https://site.api.espn.com/apis/site/v2/sports/soccer/bra.camp.mineiro/teams/7632/schedule?fixture=true"],
            mineiro.Urls);
    }

    [Fact]
    public async Task Sources_without_secret_is_unauthorized()
    {
        var response = await api.CreateClient().GetAsync("/internal/fixtures/sources", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Sync_saves_the_fixtures_of_every_enabled_competition()
    {
        var result = await SyncAsync(
            Season(SerieA, EspnJson.Game("1")),
            Season(CopaDoBrasil, EspnJson.Game("2", "Grêmio", season: "Semifinals")),
            Season(Mineiro, EspnJson.Game("3", "Cruzeiro", season: "Regular Season")));

        AssertCounts(result, 3, 3, 0, 0);
        await using var db = api.CreateDbContext();
        var saved = await db.Fixtures.OrderBy(f => f.ExternalId).ToListAsync(Ct);
        Assert.Equal(["Brasileirão", "Copa do Brasil", "Campeonato Mineiro"], saved.Select(f => f.Competition));
        Assert.Equal("Bahia", saved[0].Opponent);
        Assert.Equal(Kickoff, saved[0].StartsAt);
        Assert.Equal("Semifinal", saved[1].Round);
        Assert.Equal("Fase de classificação", saved[2].Round);
    }

    [Fact]
    public async Task Season_and_upcoming_answers_are_merged_into_one_competition()
    {
        var result = await SyncAsync(new Sent(Mineiro,
            EspnJson.Schedule(EspnJson.Finished("1", "Tombense")),
            EspnJson.Schedule(EspnJson.Game("2", "Itabirito", at: new(2027, 1, 6, 23, 0, 0, TimeSpan.Zero), home: true))));

        AssertCounts(result, 2, 2, 0, 0);
    }

    [Fact]
    public async Task Brasileirao_rounds_are_numbered_by_order_within_each_year()
    {
        await SyncAsync(Season(SerieA,
            EspnJson.Game("3", at: new(2026, 5, 1, 22, 0, 0, TimeSpan.Zero)),
            EspnJson.Game("1", at: new(2026, 1, 28, 22, 0, 0, TimeSpan.Zero)),
            EspnJson.Game("2", at: new(2026, 2, 4, 22, 0, 0, TimeSpan.Zero)),
            EspnJson.Game("4", at: new(2027, 1, 30, 22, 0, 0, TimeSpan.Zero))));

        await using var db = api.CreateDbContext();
        var rounds = await db.Fixtures.OrderBy(f => f.StartsAt).Select(f => f.Round).ToListAsync(Ct);
        Assert.Equal(["1", "2", "3", "1"], rounds);
    }

    [Fact]
    public async Task Fixtures_months_ahead_are_kept()
    {
        var farAway = Kickoff.AddMonths(8);

        await SyncAsync(Season(Mineiro, EspnJson.Game("9", "Cruzeiro", at: farAway)));

        await using var db = api.CreateDbContext();
        Assert.Equal(farAway, (await db.Fixtures.SingleAsync(Ct)).StartsAt);
    }

    [Fact]
    public async Task Sync_twice_without_changes_does_not_duplicate_or_update()
    {
        await SyncAsync(Season(SerieA, EspnJson.Game("1")));

        var second = await SyncAsync(Season(SerieA, EspnJson.Game("1")));

        AssertCounts(second, 1, 0, 0, 0);
        await using var db = api.CreateDbContext();
        Assert.Equal(1, await db.Fixtures.CountAsync(Ct));
    }

    [Fact]
    public async Task Sync_with_nothing_ahead_finishes_without_error()
    {
        var result = await SyncAsync();

        AssertCounts(result, 0, 0, 0, 0);
    }

    [Fact]
    public async Task Rescheduled_fixture_moves_the_linked_event_and_keeps_its_status_and_title()
    {
        await SyncAsync(Season(SerieA, EspnJson.Game("1")));
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);
        var later = Kickoff.AddHours(2);

        var result = await SyncAsync(Season(SerieA, EspnJson.Game("1", at: later)));

        Assert.Equal(1, result.Updated);
        Assert.Equal(1, result.EventsUpdated);
        await using var check = api.CreateDbContext();
        var saved = await check.Events.SingleAsync(e => e.Id == ev.Id, Ct);
        Assert.Equal(later, saved.StartsAt);
        Assert.Equal(EventStatus.Confirmed, saved.Status);
        Assert.Equal("Atlético x Bahia", saved.Title);
    }

    [Fact]
    public async Task Postponed_fixture_postpones_the_event_and_returning_to_the_calendar_reschedules_it()
    {
        await SyncAsync(Season(SerieA, EspnJson.Game("1")));
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Voting);

        await SyncAsync(Season(SerieA, EspnJson.Game("1", status: "STATUS_POSTPONED")));
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Postponed, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);

        await SyncAsync(Season(SerieA, EspnJson.Game("1", at: Kickoff.AddDays(10))));
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Scheduled, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Finished_fixture_does_not_touch_a_confirmed_event_status()
    {
        await SyncAsync(Season(SerieA, EspnJson.Game("1")));
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);

        await SyncAsync(Season(SerieA, EspnJson.Finished("1", "Bahia", home: false)));

        await using var check = api.CreateDbContext();
        Assert.Equal(EventStatus.Confirmed, (await check.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Competition_missing_from_the_body_is_reported_and_the_others_are_still_saved()
    {
        var response = await PostSyncAsync(Season(CopaDoBrasil, EspnJson.Game("2", "Grêmio")));

        var result = (await response.Content.ReadFromJsonAsync<SyncFixtures.Response>(Json.Options, Ct))!;
        Assert.Equal(["Brasileirão", "Sul-Americana", "Campeonato Mineiro"], result.FailedCompetitions);
        Assert.Equal(1, result.Created);
        await using var db = api.CreateDbContext();
        Assert.Equal("Copa do Brasil", (await db.Fixtures.SingleAsync(Ct)).Competition);
    }

    [Fact]
    public async Task Empty_body_reports_every_competition_as_failed_and_saves_nothing()
    {
        var response = await InternalClient().PostAsJsonAsync("/internal/fixtures/sync", new { }, Ct);

        var result = (await response.Content.ReadFromJsonAsync<SyncFixtures.Response>(Json.Options, Ct))!;
        Assert.Equal(4, result.FailedCompetitions.Length);
        await using var db = api.CreateDbContext();
        Assert.Equal(0, await db.Fixtures.CountAsync(Ct));
    }
}
