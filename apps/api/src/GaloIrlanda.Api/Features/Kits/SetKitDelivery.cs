using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Kits;

/// <summary>Marca o kit como entregue, ou desfaz a marcação feita por engano.</summary>
public static class SetKitDelivery
{
    public sealed record Request(bool Delivered, uint Version);

    public sealed record Response(DateTimeOffset? DeliveredAt, uint Version);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}/delivery", Handle).WithName(nameof(SetKitDelivery))
            .WithSummary("Marca ou desmarca a entrega do kit")
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, NotFound>> Handle(
        Guid id, Request request, AppDbContext db, CurrentUser currentUser, TimeProvider clock, CancellationToken ct)
    {
        var order = await db.KitOrders.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (order is null) return TypedResults.NotFound();

        db.Entry(order).Property(k => k.Version).OriginalValue = request.Version;
        if (request.Delivered)
        {
            order.DeliveredAt ??= clock.GetUtcNow();
            order.DeliveredBy ??= currentUser.Id;
        }
        else
        {
            order.DeliveredAt = null;
            order.DeliveredBy = null;
        }
        // Sempre grava: assim uma versão velha dá conflito mesmo quando nada mudaria.
        db.Entry(order).Property(k => k.DeliveredAt).IsModified = true;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new Response(order.DeliveredAt, order.Version));
    }
}
