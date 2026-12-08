using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>Os pedidos pagos, os mais antigos a entregar primeiro.</summary>
public static class ListOrders
{
    public sealed record Line(string ProductName, string VariantLabel, int Quantity, Guid? BatchId);

    public sealed record Item(
        Guid Id, int Number, string CustomerName, string Email, string? Phone, OrderStatus Status,
        DeliveryMethod Delivery, string? ShippingName, string? AddressLine1, string? AddressLine2, string? Town,
        string? County, string? Eircode, int TotalCents, DateTimeOffset? PaidAt, DateTimeOffset? FulfilledAt,
        uint Version, IReadOnlyList<Line> Items);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/orders", Handle).WithName(nameof(ListOrders)).WithSummary("Lista os pedidos da loja");

    private static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PageRequest page, AppDbContext db, CancellationToken ct,
        OrderStatus? status = null, DeliveryMethod? delivery = null, Guid? batchId = null)
    {
        var orders = db.Orders.Where(o => o.Status != OrderStatus.Pending && o.Status != OrderStatus.Expired);
        if (status is { } wanted) orders = orders.Where(o => o.Status == wanted);
        if (delivery is { } method) orders = orders.Where(o => o.Delivery == method);
        if (batchId is { } batch) orders = orders.Where(o => o.Items.Any(i => i.BatchId == batch));

        var result = await (
                from o in orders
                join user in db.Users on o.UserId equals user.Id
                orderby o.Status != OrderStatus.Paid, o.PaidAt, o.Number
                select new Item(
                    o.Id, o.Number, user.FullName ?? user.DisplayName, user.Email, user.Phone, o.Status, o.Delivery,
                    o.ShippingName, o.AddressLine1, o.AddressLine2, o.Town, o.County, o.Eircode, o.TotalCents,
                    o.PaidAt, o.FulfilledAt, o.Version,
                    o.Items.Select(i => new Line(i.ProductName, i.VariantLabel, i.Quantity, i.BatchId)).ToList()))
            .ToPagedAsync(page, ct);

        return TypedResults.Ok(result);
    }
}
