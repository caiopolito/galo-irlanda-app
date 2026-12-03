using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Events;

/// <summary>Solta o evento do calendário: horário, adversário e competição voltam a ser editáveis à mão.</summary>
public static class UnlinkEventFixture
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}/fixture", Handle)
            .WithName(nameof(UnlinkEventFixture))
            .WithSummary("Desvincula o evento do jogo do calendário");

    private static async Task<Results<NoContent, NotFound>> Handle(Guid id, AppDbContext db, CancellationToken ct)
    {
        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null) return TypedResults.NotFound();

        ev.FixtureId = null;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
