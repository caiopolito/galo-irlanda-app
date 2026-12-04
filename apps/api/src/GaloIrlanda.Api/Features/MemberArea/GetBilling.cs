using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Stripe;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>Mensalidade ou anuidade: valor, situação, próxima cobrança, cartão, recibos (lidos na hora do Stripe) e kit.</summary>
public static class GetBilling
{
    public sealed record Invoice(DateTimeOffset Date, long AmountCents, string Currency, string? ReceiptUrl);

    public sealed record Kit(DateTimeOffset PurchasedAt, DateTimeOffset? DeliveredAt);

    /// <summary><c>FeeCents</c>: o valor cobrado por período (<c>Membership.Interval</c>). <c>Kit</c>: o mais recente.</summary>
    public sealed record Response(
        long? FeeCents, string Currency, MembershipState Membership, string? CardLast4, IReadOnlyList<Invoice> Invoices,
        Kit? Kit);

    public sealed record PortalResponse(string Url);

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/billing", Handle).WithName(nameof(GetBilling)).WithSummary("Mensalidade e recibos");
        group.MapPost("/billing/portal", Portal).WithName("OpenBillingPortal")
            .WithSummary("Abre o portal do Stripe (cartão, recibos, cancelamento)");
    }

    private static async Task<Ok<Response>> Handle(
        CurrentUser currentUser, AppDbContext db, IStripeGateway stripe, IOptions<StripeOptions> options, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var settings = await db.SiteSettings.SingleAsync(ct);
        var subscription = await MemberStatus.LatestSubscriptionAsync(db, userId, ct);
        var state = subscription is null ? MembershipState.None : MembershipState.From(subscription);

        var billing = subscription is not null && options.Value.IsConfigured
            ? await stripe.GetBillingAsync(subscription.StripeCustomerId, subscription.StripeSubscriptionId, ct)
            : new BillingSummary(null, []);
        // Sem o Stripe, só resta o valor mensal das configurações; para anual não há o que mostrar.
        var fee = billing.RecurringAmountCents
            ?? (state.Interval == BillingInterval.Year ? null : settings.MembershipFeeCents);
        var kit = await db.KitOrders.Where(k => k.UserId == userId)
            .OrderByDescending(k => k.PurchasedAt)
            .Select(k => new Kit(k.PurchasedAt, k.DeliveredAt))
            .FirstOrDefaultAsync(ct);

        return TypedResults.Ok(new Response(fee, billing.Currency?.ToUpperInvariant() ?? settings.MembershipCurrency,
            state, billing.CardLast4,
            billing.Invoices.Select(i => new Invoice(i.Date, i.AmountCents, i.Currency, i.ReceiptUrl)).ToList(), kit));
    }

    private static async Task<Results<Ok<PortalResponse>, NotFound>> Portal(
        CurrentUser currentUser, AppDbContext db, IStripeGateway stripe, IConfiguration configuration, CancellationToken ct)
    {
        var subscription = await MemberStatus.LatestSubscriptionAsync(db, currentUser.Id!.Value, ct);
        if (subscription is null) return TypedResults.NotFound();

        var language = Languages.Current;
        var back = $"{configuration["Site:PublicUrl"]}{Languages.Path(language, "/member")}";
        var url = await stripe.CreatePortalUrlAsync(subscription.StripeCustomerId, back, language, ct);
        return TypedResults.Ok(new PortalResponse(url));
    }
}
