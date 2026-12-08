using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Integrations.Stripe;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Comprar: confere preço, estoque e lote, reserva o estoque e devolve o endereço do checkout do Stripe. O pedido
/// só vale quando o webhook confirma o pagamento.
/// </summary>
public static class StartShopCheckout
{
    private const int MaxOpenCheckouts = 3;

    public sealed record Line(Guid VariantId, int Quantity);

    /// <summary>Correio só para a Irlanda.</summary>
    public sealed record Address(string Name, string Line1, string? Line2, string Town, string County, string Eircode);

    /// <summary><c>Client = "native"</c> faz o checkout voltar para o app em vez do site.</summary>
    public sealed record Request(
        IReadOnlyList<Line> Items, DeliveryMethod Delivery, Address? Address = null, string? Client = null);

    public sealed record Response(Guid OrderId, string CheckoutUrl);

    // O app não abre rota com isto: a tela do pagamento ouve o link e fecha o navegador (`+native-intent.tsx`).
    private const string AppReturn = "galoirlanda://checkout-return";

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Items).NotEmpty().Must(i => i is null || i.Count <= 20);
            RuleForEach(x => x.Items).ChildRules(i => i.RuleFor(l => l.Quantity).InclusiveBetween(1, 10));
            RuleFor(x => x.Delivery).IsInEnum();
            RuleFor(x => x.Address).NotNull().When(x => x.Delivery == DeliveryMethod.Post);
            When(x => x.Delivery == DeliveryMethod.Post && x.Address is not null, () =>
            {
                RuleFor(x => x.Address!.Name).NotEmpty().MaximumLength(120).OverridePropertyName("name");
                RuleFor(x => x.Address!.Line1).NotEmpty().MaximumLength(120).OverridePropertyName("line1");
                RuleFor(x => x.Address!.Line2).MaximumLength(120).OverridePropertyName("line2");
                RuleFor(x => x.Address!.Town).NotEmpty().MaximumLength(60).OverridePropertyName("town");
                RuleFor(x => x.Address!.County).NotEmpty().MaximumLength(30).OverridePropertyName("county");
                RuleFor(x => x.Address!.Eircode).NotEmpty().Must(Eircodes.IsValid)
                    .WithMessage(_ => Texts.EircodeInvalid).OverridePropertyName("eircode");
            });
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/checkout", Handle)
            .WithName(nameof(StartShopCheckout))
            .WithSummary("Compra na loja: devolve o link de pagamento")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem, ProblemHttpResult>> Handle(
        Request request, CurrentUser currentUser, AppDbContext db, IStripeGateway stripe,
        IOptions<StripeOptions> options, IConfiguration configuration, TimeProvider clock, CancellationToken ct)
    {
        if (!options.Value.IsConfigured)
            return TypedResults.Problem(statusCode: 503, title: Texts.PaymentNotReady);

        var userId = currentUser.Id!.Value;
        var now = clock.GetUtcNow();
        if (await db.Orders.CountAsync(o => o.UserId == userId && o.Status == OrderStatus.Pending && o.ExpiresAt > now, ct)
            >= MaxOpenCheckouts)
            return Invalid("items", Texts.ShopTooManyCheckouts);

        var rates = request.Delivery == DeliveryMethod.Post
            ? await db.ShippingRates.AsNoTracking().ToListAsync(ct)
            : [];
        if (request.Delivery == DeliveryMethod.Post && rates.Count == 0) return Invalid("delivery", Texts.ShopNoPost);

        var wanted = request.Items.GroupBy(i => i.VariantId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var ids = wanted.Keys.ToList();
        var found = await (
                from variant in db.ProductVariants
                join product in db.Products on variant.ProductId equals product.Id
                where ids.Contains(variant.Id) && variant.IsActive && product.IsActive
                select new
                {
                    variant.Id, variant.PriceCents, variant.Label, variant.LabelEn,
                    product.Name, product.NameEn, product.Kind, product.MemberDiscountPercent, product.WeightGrams,
                    BatchId = db.ProductBatches
                        .Where(b => b.ProductId == product.Id && b.Status == BatchStatus.Open && b.ClosesAt > now)
                        .Select(b => (Guid?)b.Id).FirstOrDefault(),
                })
            .ToListAsync(ct);
        if (found.Count != wanted.Count || found.Any(f => f.Kind == ProductKind.Batch && f.BatchId is null))
            return Invalid("items", Texts.ShopItemUnavailable);

        var member = await db.Subscriptions
            .AnyAsync(s => s.UserId == userId && Subscription.ActiveStatuses.Contains(s.Status), ct);
        var english = Languages.Current == Languages.English;

        var shipping = 0;
        if (request.Delivery == DeliveryMethod.Post)
        {
            if (ShopPricing.Shipping(rates, found.Sum(f => f.WeightGrams * wanted[f.Id])) is not { } fee)
                return Invalid("delivery", Texts.ShopTooHeavy);
            shipping = fee;
        }

        // Reserva, pedido e checkout juntos: se o Stripe falhar, nada fica.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var items = new List<OrderItem>();
        var orderId = Guid.CreateVersion7();
        foreach (var f in found)
        {
            var quantity = wanted[f.Id];
            if (f.Kind == ProductKind.Stock && await db.ProductVariants
                    .Where(v => v.Id == f.Id && v.Stock >= quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => v.Stock - quantity), ct) == 0)
                return Invalid("items", Texts.ShopOutOfStock);

            items.Add(new OrderItem
            {
                OrderId = orderId, VariantId = f.Id, BatchId = f.Kind == ProductKind.Batch ? f.BatchId : null,
                ProductName = english ? f.NameEn ?? f.Name : f.Name,
                VariantLabel = english ? f.LabelEn ?? f.Label : f.Label,
                Quantity = quantity,
                UnitPriceCents = member ? ShopPricing.MemberPrice(f.PriceCents, f.MemberDiscountPercent) : f.PriceCents,
            });
        }

        var address = request.Delivery == DeliveryMethod.Post ? request.Address : null;
        var order = new Order
        {
            Id = orderId,
            UserId = userId,
            Delivery = request.Delivery,
            ShippingName = address?.Name.Trim(),
            AddressLine1 = address?.Line1.Trim(),
            AddressLine2 = string.IsNullOrWhiteSpace(address?.Line2) ? null : address.Line2.Trim(),
            Town = address?.Town.Trim(),
            County = address?.County.Trim(),
            Eircode = address is null ? null : Eircodes.Normalize(address.Eircode),
            ShippingCents = shipping,
            TotalCents = items.Sum(i => i.UnitPriceCents * i.Quantity) + shipping,
            // O Stripe exige pelo menos 30 minutos.
            ExpiresAt = now.AddMinutes(31),
        };
        order.Items.AddRange(items);
        db.Orders.Add(order);

        var lines = items.Select(i => new PaymentLine($"{i.ProductName} ({i.VariantLabel})", i.UnitPriceCents, i.Quantity)).ToList();
        if (shipping > 0) lines.Add(new PaymentLine(Texts.ShopShipping, shipping, 1));

        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).SingleAsync(ct);
        var site = configuration["Site:PublicUrl"];
        var language = Languages.Current;
        var native = request.Client == "native";
        var session = await stripe.CreatePaymentCheckoutAsync(new PaymentCheckoutRequest(
            email, lines,
            SuccessUrl: native ? $"{AppReturn}?paid=1" : $"{site}{Languages.Path(language, "/shop/thanks")}",
            CancelUrl: native ? AppReturn : $"{site}{Languages.Path(language, "/shop")}?canceled=1",
            orderId, order.ExpiresAt, language), ct);
        order.StripeCheckoutSessionId = session.SessionId;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new Response(order.Id, session.Url));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
