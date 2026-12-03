using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Fixtures;
using GaloIrlanda.Api.Integrations.TheSportsDb;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Fixtures;

public sealed class SyncFixturesTests(ApiFactory api) : IAsyncLifetime
{
    private const int SerieA = 4351;
    private const int CopaDoBrasil = 4725;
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
        bool home = false, string round = "38") =>
        new($"tsdb:{id}", at ?? Kickoff, opponent, home, round, status);

    private async Task<HttpResponseMessage> PostSyncAsync(int step)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(InternalSecretFilter.HeaderName, "segredo-de-teste");
        return await client.PostAsync($"/internal/fixtures/sync?step={step}", null, Ct);
    }

    private async Task<SyncFixtures.Response> SyncStepAsync(int step)
    {
        var response = await PostSyncAsync(step);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SyncFixtures.Response>(Json.Options, Ct))!;
    }

    /// <summary>Faz o que o workflow faz: repete com <c>nextStep</c> até acabar e soma os resultados.</summary>
    private async Task<SyncFixtures.Response> SyncAsync()
    {
        SyncFixtures.Response total = new(0, null, 0, 0, 0, 0, []);
        for (int? step = 0; step is not null;)
        {
            var part = await SyncStepAsync(step.Value);
            total = total with
            {
                Fetched = total.Fetched + part.Fetched,
                Created = total.Created + part.Created,
                Updated = total.Updated + part.Updated,
                EventsUpdated = total.EventsUpdated + part.EventsUpdated,
                FailedCompetitions = [.. total.FailedCompetitions.Union(part.FailedCompetitions)],
            };
            step = part.NextStep;
        }
        return total;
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
    public async Task Each_step_syncs_one_small_batch_and_points_to_the_next_until_the_end()
    {
        var batches = FixtureCompetitions.Batches;

        var first = await SyncStepAsync(0);
        var last = await SyncStepAsync(batches.Count - 1);

        Assert.All(batches, b => Assert.InRange(b.Rounds.Count, 1, FixtureCompetitions.RoundsPerBatch));
        Assert.Equal(1, first.NextStep);
        Assert.Null(last.NextStep);
        Assert.Equal(FixtureCompetitions.RoundsPerBatch, api.Fixtures.Calls.Count(c => c.League == batches[0].Competition.LeagueId && batches[0].Rounds.Contains(c.Round)));
        Assert.Equal(batches[0].Rounds.Count + batches[^1].Rounds.Count, api.Fixtures.Calls.Count);
    }

    [Fact]
    public async Task Full_walk_asks_for_every_round_of_the_enabled_competitions_once()
    {
        await SyncAsync();

        var expected = FixtureCompetitions.All.Where(c => c.Enabled).Sum(c => c.Rounds.Count);
        Assert.Equal(expected, api.Fixtures.Calls.Count);
        Assert.Equal(expected, api.Fixtures.Calls.Distinct().Count());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task Step_outside_the_batches_is_not_found(int step)
    {
        var response = await PostSyncAsync(step);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Sync_saves_fixtures_with_the_current_season_and_only_enabled_competitions()
    {
        api.Fixtures.Set(SerieA, "38", Match("1"));
        api.Fixtures.Set(CopaDoBrasil, "0", Match("2", "Grêmio", round: "0"));

        var result = await SyncAsync();

        AssertCounts(result, 2, 2, 0, 0);
        await using var db = api.CreateDbContext();
        var saved = await db.Fixtures.OrderBy(f => f.ExternalId).ToListAsync(Ct);
        Assert.Equal(["Brasileirão", "Copa do Brasil"], saved.Select(f => f.Competition));
        Assert.Equal("Bahia", saved[0].Opponent);
        Assert.Equal(Kickoff, saved[0].StartsAt);
        Assert.All(api.Fixtures.Calls, c => Assert.Equal(2026, c.Season));
        Assert.DoesNotContain(api.Fixtures.Calls, c => c.League == 4501); // Libertadores desligada
    }

    [Fact]
    public async Task Sync_twice_without_changes_does_not_duplicate_or_update()
    {
        api.Fixtures.Set(SerieA, "38", Match("1"));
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
        api.Fixtures.Set(SerieA, "38", Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);
        var later = Kickoff.AddHours(2);
        api.Fixtures.Set(SerieA, "38", Match("1", at: later));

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
        api.Fixtures.Set(SerieA, "38", Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Voting);

        api.Fixtures.Set(SerieA, "38", Match("1", status: FixtureStatus.Postponed));
        await SyncAsync();
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Postponed, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);

        api.Fixtures.Set(SerieA, "38", Match("1", at: Kickoff.AddDays(10)));
        await SyncAsync();
        await using (var db = api.CreateDbContext())
            Assert.Equal(EventStatus.Scheduled, (await db.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Finished_fixture_does_not_touch_a_confirmed_event_status()
    {
        api.Fixtures.Set(SerieA, "38", Match("1"));
        await SyncAsync();
        Fixture fixture;
        await using (var db = api.CreateDbContext()) fixture = await db.Fixtures.SingleAsync(Ct);
        var ev = await SeedLinkedEventAsync(fixture, EventStatus.Confirmed);

        api.Fixtures.Set(SerieA, "38", Match("1", status: FixtureStatus.Finished));
        await SyncAsync();

        await using var check = api.CreateDbContext();
        Assert.Equal(EventStatus.Confirmed, (await check.Events.SingleAsync(e => e.Id == ev.Id, Ct)).Status);
    }

    [Fact]
    public async Task Failing_competition_is_reported_and_the_others_are_still_saved()
    {
        api.Fixtures.Set(CopaDoBrasil, "0", Match("2", "Grêmio", round: "0"));
        api.Fixtures.FailingLeagues.Add(SerieA);

        var result = await SyncAsync();

        Assert.Equal(["Brasileirão"], result.FailedCompetitions);
        Assert.Equal(1, result.Created);
        await using var db = api.CreateDbContext();
        Assert.Equal("Copa do Brasil", (await db.Fixtures.SingleAsync(Ct)).Competition);
    }
}
