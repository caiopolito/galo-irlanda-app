using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Fixtures;
using GaloIrlanda.Api.Integrations.Espn;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Fixtures;

public sealed class SyncFixturesTests(ApiFactory api) : IAsyncLifetime
{
    private const string SerieA = "bra.1";
    private const string CopaDoBrasil = "bra.copa_do_brazil";
    private static readonly DateTimeOffset Kickoff = new(2026, 11, 8, 0, 30, 0, TimeSpan.Zero);
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static RemoteFixture Match(
        string id, string opponent = "Bahia", DateTimeOffset? at = null, FixtureStatus status = FixtureStatus.Scheduled,
        bool home = false, string? round = null) =>
        new($"espn:{id}", at ?? Kickoff, opponent, home, round, status);

    private async Task<HttpResponseMessage> PostSyncAsync()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(InternalSecretFilter.HeaderName, "segredo-de-teste");
        return await client.PostAsync("/internal/fixtures/sync", null, Ct);
    }

    private async Task<SyncFixtures.Response> SyncAsync()
    {
        var response = await PostSyncAsync();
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
        var response = await api.CreateClient().PostAsync("/internal/fixtures/sync", null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Sync_asks_for_each_enabled_competition_once_including_the_mineiro()
    {
        await SyncAsync();

        Assert.Equal(["bra.1", "bra.copa_do_brazil", "conmebol.sudamericana", "bra.camp.mineiro"], api.Fixtures.Calls);
        Assert.DoesNotContain("conmebol.libertadores", api.Fixtures.Calls); // desligada
    }

    [Fact]
    public async Task Sync_saves_the_fixtures_of_every_enabled_competition()
    {
        api.Fixtures.Set(SerieA, Match("1"));
        api.Fixtures.Set(CopaDoBrasil, Match("2", "Grêmio", round: "Semifinal"));
        api.Fixtures.Set("bra.camp.mineiro", Match("3", "Cruzeiro", round: "Fase de classificação"));

        var result = await SyncAsync();

        AssertCounts(result, 3, 3, 0, 0);
        await using var db = api.CreateDbContext();
        var saved = await db.Fixtures.OrderBy(f => f.ExternalId).ToListAsync(Ct);
        Assert.Equal(["Brasileirão", "Copa do Brasil", "Campeonato Mineiro"], saved.Select(f => f.Competition));
        Assert.Equal("Bahia", saved[0].Opponent);
        Assert.Equal(Kickoff, saved[0].StartsAt);
        Assert.Equal("Semifinal", saved[1].Round);
    }

    [Fact]
    public async Task Brasileirao_rounds_are_numbered_by_order_within_each_year()
    {
        api.Fixtures.Set(SerieA,
            Match("3", at: new(2026, 5, 1, 22, 0, 0, TimeSpan.Zero)),
            Match("1", at: new(2026, 1, 28, 22, 0, 0, TimeSpan.Zero)),
            Match("2", at: new(2026, 2, 4, 22, 0, 0, TimeSpan.Zero)),
            Match("4", at: new(2027, 1, 30, 22, 0, 0, TimeSpan.Zero)));

        await SyncAsync();

        await using var db = api.CreateDbContext();
        var rounds = await db.Fixtures.OrderBy(f => f.StartsAt).Select(f => f.Round).ToListAsync(Ct);
        Assert.Equal(["1", "2", "3", "1"], rounds);
    }

    [Fact]
    public async Task Fixtures_months_ahead_are_kept()
    {
        var farAway = Kickoff.AddMonths(8);
        api.Fixtures.Set("bra.camp.mineiro", Match("9", "Cruzeiro", at: farAway));

        await SyncAsync();

        await using var db = api.CreateDbContext();
        Assert.Equal(farAway, (await db.Fixtures.SingleAsync(Ct)).StartsAt);
    }

    [Fact]
    public async Task Sync_twice_without_changes_does_not_duplicate_or_update()
    {
        api.Fixtures.Set(SerieA, Match("1"));
        await SyncAsync();

        var second = await SyncAsync();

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
        api.Fixtures.Set(SerieA, Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);
        var later = Kickoff.AddHours(2);
        api.Fixtures.Set(SerieA, Match("1", at: later));

        var result = await SyncAsync();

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
        api.Fixtures.Set(SerieA, Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Voting);

        api.Fixtures.Set(SerieA, Match("1", status: FixtureStatus.Postponed));
        await SyncAsync();
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Postponed, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);

        api.Fixtures.Set(SerieA, Match("1", at: Kickoff.AddDays(10)));
        await SyncAsync();
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Scheduled, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Finished_fixture_does_not_touch_a_confirmed_event_status()
    {
        api.Fixtures.Set(SerieA, Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);

        api.Fixtures.Set(SerieA, Match("1", status: FixtureStatus.Finished));
        await SyncAsync();

        await using var check = api.CreateDbContext();
        Assert.Equal(EventStatus.Confirmed, (await check.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Failing_competition_is_reported_and_the_others_are_still_saved()
    {
        api.Fixtures.Set(CopaDoBrasil, Match("2", "Grêmio", round: "Semifinal"));
        api.Fixtures.FailingLeagues.Add(SerieA);

        var result = await SyncAsync();

        Assert.Equal(["Brasileirão"], result.FailedCompetitions);
        Assert.Equal(1, result.Created);
        await using var db = api.CreateDbContext();
        Assert.Equal("Copa do Brasil", (await db.Fixtures.SingleAsync(Ct)).Competition);
    }
}
