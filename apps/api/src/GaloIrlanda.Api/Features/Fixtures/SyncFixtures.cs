using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.TheSportsDb;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Chamado uma vez por dia pelo GitHub Actions: busca os jogos do Atlético na fonte, grava em <c>fixtures</c> e
/// repassa horário, adversário e adiamentos aos eventos vinculados (ADR 0020).
/// </summary>
public static class SyncFixtures
{
    public sealed record Response(int Fetched, int Created, int Updated, int EventsUpdated, string[] FailedCompetitions);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/fixtures/sync", Handle).WithName(nameof(SyncFixtures));

    private static async Task<Ok<Response>> Handle(
        IFootballFixtures source, AppDbContext db, TimeProvider clock, ILoggerFactory loggers, CancellationToken ct)
    {
        var log = loggers.CreateLogger("Fixtures.Sync");
        var now = clock.GetUtcNow();
        var season = now.Year;
        int fetched = 0, created = 0, updated = 0, eventsUpdated = 0;
        var failed = new List<string>();

        foreach (var competition in FixtureCompetitions.All.Where(c => c.Enabled))
        {
            var remote = new List<RemoteFixture>();
            try
            {
                foreach (var round in competition.Rounds)
                    remote.AddRange(await source.GetRoundAsync(competition.LeagueId, season, round, ct));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                // Guarda o que já veio desta competição e segue para a próxima; o sync de amanhã completa.
                log.LogWarning(ex, "Falha ao buscar {Competition} no TheSportsDB.", competition.Name);
                failed.Add(competition.Name);
            }

            var (c, u, e) = await SaveAsync(db, competition, remote, now, ct);
            fetched += remote.Count;
            created += c;
            updated += u;
            eventsUpdated += e;
        }

        return TypedResults.Ok(new Response(fetched, created, updated, eventsUpdated, [.. failed]));
    }

    private static async Task<(int Created, int Updated, int EventsUpdated)> SaveAsync(
        AppDbContext db, FixtureCompetition competition, List<RemoteFixture> remote, DateTimeOffset now, CancellationToken ct)
    {
        if (remote.Count == 0) return (0, 0, 0);

        var byId = remote.GroupBy(r => r.ExternalId).ToDictionary(g => g.Key, g => g.Last());
        var existing = await db.Fixtures.Where(f => byId.Keys.Contains(f.ExternalId))
            .ToDictionaryAsync(f => f.ExternalId, ct);

        int created = 0, updated = 0;
        var changed = new List<Fixture>();
        foreach (var r in byId.Values)
        {
            if (!existing.TryGetValue(r.ExternalId, out var fixture))
            {
                db.Fixtures.Add(new Fixture
                {
                    ExternalId = r.ExternalId,
                    StartsAt = r.StartsAt,
                    Opponent = r.Opponent,
                    IsHome = r.IsHome,
                    Competition = competition.Name,
                    Round = r.Round,
                    Status = r.Status,
                    SyncedAt = now,
                });
                created++;
                continue;
            }

            fixture.SyncedAt = now;
            if (fixture.StartsAt == r.StartsAt && fixture.Opponent == r.Opponent && fixture.IsHome == r.IsHome &&
                fixture.Competition == competition.Name && fixture.Round == r.Round && fixture.Status == r.Status)
                continue;

            fixture.StartsAt = r.StartsAt;
            fixture.Opponent = r.Opponent;
            fixture.IsHome = r.IsHome;
            fixture.Competition = competition.Name;
            fixture.Round = r.Round;
            fixture.Status = r.Status;
            changed.Add(fixture);
            updated++;
        }

        var eventsUpdated = 0;
        if (changed.Count > 0)
        {
            var ids = changed.Select(f => f.Id).ToList();
            var linked = await db.Events.Where(e => e.FixtureId != null && ids.Contains(e.FixtureId.Value)).ToListAsync(ct);
            var fixtures = changed.ToDictionary(f => f.Id);
            foreach (var ev in linked)
            {
                EventFromFixture.Apply(ev, fixtures[ev.FixtureId!.Value]);
                eventsUpdated++;
            }
        }

        await db.SaveChangesAsync(ct);
        return (created, updated, eventsUpdated);
    }
}
