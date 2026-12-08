using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>O catálogo para o admin, com o lote mais recente de cada produto.</summary>
public static class ListProducts
{
    public sealed record Variant(
        Guid Id, string Label, string? LabelEn, int PriceCents, int Stock, short SortOrder, bool IsActive, uint Version);

    public sealed record Batch(
        Guid Id, BatchStatus Status, DateTimeOffset ClosesAt, int MinimumQuantity, int Ordered, bool Extended, uint Version);

    public sealed record Item(
        Guid Id, string Name, string? NameEn, string? Description, string? DescriptionEn, Guid? PhotoId, ProductKind Kind,
        short MemberDiscountPercent, int WeightGrams, short SortOrder, bool IsActive, uint Version, Batch? Batch,
        IReadOnlyList<Variant> Variants);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/products", Handle).WithName(nameof(ListProducts)).WithSummary("Lista os produtos da loja");

    private static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.Products
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
            .Select(p => new Item(
                p.Id, p.Name, p.NameEn, p.Description, p.DescriptionEn, p.PhotoId, p.Kind, p.MemberDiscountPercent, p.WeightGrams,
                p.SortOrder, p.IsActive, p.Version,
                db.ProductBatches.Where(b => b.ProductId == p.Id).OrderByDescending(b => b.CreatedAt)
                    .Select(b => new Batch(b.Id, b.Status, b.ClosesAt, b.MinimumQuantity, db.OrderItems
                        .Where(i => i.BatchId == b.Id && db.Orders.Any(o => o.Id == i.OrderId
                            && (o.Status == OrderStatus.Paid || o.Status == OrderStatus.Fulfilled)))
                        .Sum(i => i.Quantity), b.Extended, b.Version))
                    .FirstOrDefault(),
                p.Variants.OrderBy(v => v.SortOrder).ThenBy(v => v.Label)
                    .Select(v => new Variant(v.Id, v.Label, v.LabelEn, v.PriceCents, v.Stock, v.SortOrder, v.IsActive, v.Version))
                    .ToList()))
            .ToListAsync(ct));
}
