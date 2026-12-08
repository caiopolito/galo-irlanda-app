using GaloIrlanda.Api.Domain;

namespace GaloIrlanda.Api.Features.Shop;

internal static class ShopPricing
{
    /// <summary>O preço com o desconto de sócio, arredondado ao centavo.</summary>
    public static int MemberPrice(int priceCents, int discountPercent) =>
        priceCents - (int)Math.Round(priceCents * discountPercent / 100m, MidpointRounding.AwayFromZero);

    /// <summary>Envelope ou caixa, somado ao peso dos itens. A mesma conta está em <c>@galo/shared</c>.</summary>
    public const int PackagingGrams = 50;

    /// <summary>A faixa mais leve que comporta o pedido; <c>null</c> sem faixas ou pesado demais para o correio.</summary>
    public static int? Shipping(IEnumerable<ShippingRate> rates, int itemsGrams) => rates
        .Where(r => r.MaxGrams >= itemsGrams + PackagingGrams)
        .OrderBy(r => r.MaxGrams)
        .Select(r => (int?)r.PriceCents)
        .FirstOrDefault();
}
