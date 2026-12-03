using System.Text.Json;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Espn;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Chamado uma vez por dia pelo GitHub Actions, que busca o calendário na ESPN (ela bloqueia o IP do Fly.io) e
/// entrega o JSON aqui (ADR 0022, 0023). Grava os jogos do Atlético em <c>fixtures</c> e repassa horário,
/// adversário e adiamentos aos eventos vinculados (ADR 0020). Competição que não veio no corpo conta como falha.
/// </summary>
public static class SyncFixtures
{
    /// <summary>As respostas da ESPN de uma competição, na ordem de <see cref="EspnSchedule.Urls"/>.</summary>
    public sealed record CompetitionPayload(string Slug, JsonElement[] Schedules);

    public sealed record Request(List<CompetitionPayload>? Competitions);

    public sealed record Response(int Fetched, int Created, int Updated, int EventsUpdated, string[] FailedCompetitions);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/fixtures/sync", Handle).WithName(nameof(SyncFixtures));

    private static async Task<Ok<Response>> Handle(
        Request request, AppDbContext db, TimeProvider clock, ILoggerFactory loggers, CancellationToken ct)
    {
        var log = loggers.CreateLogger("Fixtures.Sync");
        var now = clock.GetUtcNow();
        int fetched = 0, created = 0, updated = 0, eventsUpdated = 0;
        var failed = new List<string>();
        var sent = (request.Competitions ?? []).GroupBy(c => c.Slug).ToDictionary(g => g.Key, g => g.Last());

        foreach (var competition in FixtureCompetitions.All.Where(c => c.Enabled))
        {
            IReadOnlyList<RemoteFixture> remote;
            try
            {
                if (!sent.TryGetValue(competition.Slug, out var payload))
                    throw new InvalidOperationException("O workflow não trouxe esta competição.");
                remote = EspnSchedule.Parse(payload.Schedules);
            }
            catch (Exception ex) when (ex is InvalidOperationException or JsonException)
            {
                // Uma competição fora do ar não impede as outras; o sync de amanhã tenta de novo.
                log.LogWarning(ex, "Sem calendário de {Competition}.", competition.Name);
                failed.Add(competition.Name);
                continue;
            }

            if (competition.NumberedRounds) remote = NumberRounds(remote);
            var (c, u, e) = await SaveAsync(db, competition, remote, now, ct);
            fetched += remote.Count;
            created += c;
            updated += u;
            eventsUpdated += e;
        }

        return TypedResults.Ok(new Response(fetched, created, updated, eventsUpdated, [.. failed]));
    }

    /// <summary>Rodada = posição do jogo no ano (o calendário dos pontos corridos cabe num ano civil).</summary>
    private static List<RemoteFixture> NumberRounds(IReadOnlyList<RemoteFixture> remote) =>
    [
        .. remote.GroupBy(r => r.StartsAt.Year).SelectMany(year =>
            year.OrderBy(r => r.StartsAt).Select((r, i) => r with { Round = (i + 1).ToString() })),
    ];

    private static async Task<(int Created, int Updated, int EventsUpdated)> SaveAsync(
        AppDbContext db, FixtureCompetition competition, IReadOnlyList<RemoteFixture> remote, DateTimeOffset now, CancellationToken ct)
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
