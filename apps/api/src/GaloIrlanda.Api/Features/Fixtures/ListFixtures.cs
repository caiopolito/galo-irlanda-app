using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Jogos do calendário para o admin escolher ao criar um evento. <c>scope</c>: <c>upcoming</c> (padrão) ou
/// <c>all</c>; <c>freeOnly</c> esconde os que já têm evento.
/// </summary>
public static class ListFixtures
{
    public sealed record Item(
        Guid Id,
        DateTimeOffset StartsAt,
        string Opponent,
        bool IsHome,
        string Competition,
        string? Round,
        FixtureStatus Status,
        Guid? EventId);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", Handle).WithName(nameof(ListFixtures)).WithSummary("Lista os jogos do calendário");

    private static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PageRequest page, AppDbContext db, TimeProvider clock, CancellationToken ct,
        string scope = "upcoming", bool freeOnly = false)
    {
        var now = clock.GetUtcNow();
        var all = scope == "all";
        var filtered = db.Fixtures.AsQueryable();
        if (!all) filtered = filtered.Where(f => f.StartsAt >= now.AddHours(-3));
        if (freeOnly) filtered = filtered.Where(f => !db.Events.Any(e => e.FixtureId == f.Id));
        var query = all ? filtered.OrderByDescending(f => f.StartsAt) : filtered.OrderBy(f => f.StartsAt);

        var result = await query
            .Select(f => new Item(f.Id, f.StartsAt, f.Opponent, f.IsHome, f.Competition, f.Round, f.Status,
                db.Events.Where(e => e.FixtureId == f.Id).Select(e => (Guid?)e.Id).FirstOrDefault()))
            .ToPagedAsync(page, ct);

        return TypedResults.Ok(result);
    }
}
