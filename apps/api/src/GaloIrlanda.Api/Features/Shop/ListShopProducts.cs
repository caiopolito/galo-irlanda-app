using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>A vitrine, aberta sem login. O preço de sócio é conferido de novo no checkout.</summary>
public static class ListShopProducts
{
    public sealed record Variant(Guid Id, string Label, int PriceCents, int MemberPriceCents, bool Available);

    public sealed record Batch(DateTimeOffset ClosesAt, int MinimumQuantity, int Ordered);

    public sealed record Item(
        Guid Id, string Name, string? Description, string? PhotoUrl, ProductKind Kind, int MemberDiscountPercent,
        int WeightGrams, Batch? Batch, IReadOnlyList<Variant> Variants);

    public sealed record ShippingTier(int MaxGrams, int PriceCents);

    /// <summary><c>ShippingRates</c> vazio: por enquanto só retirada. O peso do pedido leva a embalagem junto.</summary>
    public sealed record Response(
        IReadOnlyList<ShippingTier> ShippingRates, int PackagingGrams, IReadOnlyList<Item> Products);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/products", Handle).WithName(nameof(ListShopProducts)).WithSummary("Os produtos à venda");

    private static async Task<Ok<Response>> Handle(
        AppDbContext db, IObjectStorage storage, TimeProvider clock, CancellationToken ct)
    {
        var english = Languages.Current == Languages.English;
        var now = clock.GetUtcNow();
        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Variants.Any(v => v.IsActive))
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                Name = english ? p.NameEn ?? p.Name : p.Name,
                Description = english ? p.DescriptionEn ?? p.Description : p.Description,
                PhotoId = db.Photos
                    .Where(f => f.Id == p.PhotoId && f.Visibility == PhotoVisibility.Public && f.DeletedAt == null)
                    .Select(f => (Guid?)f.Id).FirstOrDefault(),
                p.Kind,
                p.MemberDiscountPercent,
                p.WeightGrams,
                Batch = db.ProductBatches
                    .Where(b => b.ProductId == p.Id && b.Status == BatchStatus.Open && b.ClosesAt > now)
                    .Select(b => new Batch(b.ClosesAt, b.MinimumQuantity, db.OrderItems
                        .Where(i => i.BatchId == b.Id && db.Orders.Any(o => o.Id == i.OrderId
                            && (o.Status == OrderStatus.Paid || o.Status == OrderStatus.Fulfilled)))
                        .Sum(i => i.Quantity)))
                    .FirstOrDefault(),
                Variants = p.Variants.Where(v => v.IsActive).OrderBy(v => v.SortOrder).ThenBy(v => v.Label)
                    .Select(v => new { v.Id, Label = english ? v.LabelEn ?? v.Label : v.Label, v.PriceCents, v.Stock })
                    .ToList(),
            })
            .ToListAsync(ct);

        var rates = await db.ShippingRates.AsNoTracking()
            .OrderBy(r => r.MaxGrams).Select(r => new ShippingTier(r.MaxGrams, r.PriceCents)).ToListAsync(ct);
        return TypedResults.Ok(new Response(rates, ShopPricing.PackagingGrams, products.Select(p => new Item(
            p.Id, p.Name, p.Description,
            p.PhotoId is { } photo ? storage.PhotoBaseUrl(photo) : null,
            p.Kind, p.MemberDiscountPercent, p.WeightGrams, p.Batch,
            p.Variants.Select(v => new Variant(
                v.Id, v.Label, v.PriceCents, ShopPricing.MemberPrice(v.PriceCents, p.MemberDiscountPercent),
                p.Kind == ProductKind.Batch ? p.Batch is not null : v.Stock > 0)).ToList())).ToList()));
    }
}
