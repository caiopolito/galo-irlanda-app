using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>Os pedidos pagos de quem está logado (checkout abandonado não aparece).</summary>
public static class ListMyOrders
{
    public sealed record Line(string ProductName, string VariantLabel, int Quantity, int UnitPriceCents);

    public sealed record Item(
        Guid Id, int Number, OrderStatus Status, DeliveryMethod Delivery, int ShippingCents, int TotalCents,
        DateTimeOffset CreatedAt, DateTimeOffset? FulfilledAt, IReadOnlyList<Line> Items);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/orders", Handle).WithName(nameof(ListMyOrders)).WithSummary("Meus pedidos na loja");

    private static async Task<Ok<List<Item>>> Handle(CurrentUser currentUser, AppDbContext db, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        return TypedResults.Ok(await db.Orders
            .Where(o => o.UserId == userId && o.Status != OrderStatus.Pending && o.Status != OrderStatus.Expired)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new Item(
                o.Id, o.Number, o.Status, o.Delivery, o.ShippingCents, o.TotalCents, o.CreatedAt, o.FulfilledAt,
                o.Items.Select(i => new Line(i.ProductName, i.VariantLabel, i.Quantity, i.UnitPriceCents)).ToList()))
            .ToListAsync(ct));
    }
}
