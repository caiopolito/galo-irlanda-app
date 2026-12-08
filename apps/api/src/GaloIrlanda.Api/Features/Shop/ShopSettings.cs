using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>O frete por faixa de peso. A lista vai inteira; vazia, a loja só oferece retirada.</summary>
public static class ShopSettings
{
    public sealed record Rate(int MaxGrams, int PriceCents);

    public sealed record Request(IReadOnlyList<Rate> ShippingRates);

    public sealed record Response(IReadOnlyList<Rate> ShippingRates);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.ShippingRates).NotNull()
                .Must(r => r is null || r.Count <= 10)
                .Must(r => r is null || r.Select(x => x.MaxGrams).Distinct().Count() == r.Count)
                .WithMessage(_ => Texts.ShopRateRepeated);
            RuleForEach(x => x.ShippingRates).ChildRules(r =>
            {
                r.RuleFor(x => x.MaxGrams).InclusiveBetween(1, 30_000);
                r.RuleFor(x => x.PriceCents).InclusiveBetween(0, 10_000);
            });
        }
    }

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/settings", Get).WithName("GetShopSettings").WithSummary("O frete da loja");
        group.MapPut("/settings", Update).WithName("UpdateShopSettings").WithSummary("Define o frete da loja")
            .WithValidation<Request>();
    }

    private static async Task<Ok<Response>> Get(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(new Response(await db.ShippingRates.AsNoTracking()
            .OrderBy(r => r.MaxGrams).Select(r => new Rate(r.MaxGrams, r.PriceCents)).ToListAsync(ct)));

    private static async Task<Ok<Response>> Update(Request request, AppDbContext db, CancellationToken ct)
    {
        var current = await db.ShippingRates.ToDictionaryAsync(r => r.MaxGrams, ct);
        foreach (var rate in request.ShippingRates)
        {
            if (current.Remove(rate.MaxGrams, out var existing)) existing.PriceCents = rate.PriceCents;
            else db.ShippingRates.Add(new ShippingRate { MaxGrams = rate.MaxGrams, PriceCents = rate.PriceCents });
        }
        db.ShippingRates.RemoveRange(current.Values);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(request.ShippingRates.OrderBy(r => r.MaxGrams).ToList()));
    }
}
