using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Domain;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace GaloIrlanda.Api.Integrations.Stripe;

public sealed class StripeOptions
{
    public string? SecretKey { get; set; }
    public string? WebhookSecret { get; set; }
    /// <summary>Preços criados no painel do Stripe (ver <c>docs/integracoes/stripe.md</c>).</summary>
    public StripePriceIds Prices { get; set; } = new();
    /// <summary>Configuração antiga de preço único: vale como mensalidade enquanto <c>Prices:Monthly</c> estiver vazio.</summary>
    public string? PriceId { get; set; }

    public string? MonthlyPriceId => string.IsNullOrWhiteSpace(Prices.Monthly) ? PriceId : Prices.Monthly;

    public bool IsConfigured =>
        !string.IsNullOrEmpty(SecretKey) && !string.IsNullOrEmpty(WebhookSecret) && !string.IsNullOrWhiteSpace(MonthlyPriceId);
}

/// <summary>Ids <c>price_...</c>: dois recorrentes e dois de cobrança única (o kit). Tarifa sem preço não é oferecida.</summary>
public sealed class StripePriceIds
{
    public string? Monthly { get; set; }
    public string? Yearly { get; set; }
    public string? KitMonthly { get; set; }
    public string? KitYearly { get; set; }
}

/// <summary><c>CustomerId</c>: cliente do Stripe de quem já foi sócio, para não duplicar.</summary>
public sealed record CheckoutRequest(
    string Email, IReadOnlyList<string> PriceIds, string SuccessUrl, string CancelUrl,
    IReadOnlyDictionary<string, string> Metadata, string? CustomerId = null, string Locale = Languages.Portuguese);

/// <summary>Preço lido do Stripe. <c>Interval</c> só vem em preço recorrente de 1 mês ou 1 ano.</summary>
public sealed record StripePrice(long? AmountCents, string Currency, bool IsRecurring, BillingInterval? Interval, bool IsActive);

/// <summary>Compra única da loja. <c>OrderId</c> volta nos metadados do webhook.</summary>
public sealed record PaymentCheckoutRequest(
    string Email, IReadOnlyList<PaymentLine> Lines, string SuccessUrl, string CancelUrl, Guid OrderId,
    DateTimeOffset ExpiresAt, string Locale);

public sealed record PaymentLine(string Name, long UnitAmountCents, int Quantity);

public sealed record CheckoutLink(string SessionId, string Url);

public sealed record SubscriptionState(
    string Status, DateTimeOffset? CurrentPeriodEnd, bool CancelAtPeriodEnd, BillingInterval? Interval = null);

public sealed record InvoiceSummary(DateTimeOffset Date, long AmountCents, string Currency, string? ReceiptUrl);

public sealed record BillingSummary(
    string? CardLast4, IReadOnlyList<InvoiceSummary> Invoices, long? RecurringAmountCents = null, string? Currency = null);

/// <summary>Chamadas ao Stripe usadas pela torcida. Interface para os testes não falarem com o Stripe.</summary>
public interface IStripeGateway
{
    Task<string> CreateCheckoutUrlAsync(CheckoutRequest request, CancellationToken ct);
    Task<CheckoutLink> CreatePaymentCheckoutAsync(PaymentCheckoutRequest request, CancellationToken ct);
    Task<StripePrice> GetPriceAsync(string priceId, CancellationToken ct);
    Task<SubscriptionState> GetSubscriptionAsync(string subscriptionId, CancellationToken ct);
    /// <summary>Cartão e últimos recibos pagos, lidos na hora do Stripe (não guardamos dados de pagamento).</summary>
    Task<BillingSummary> GetBillingAsync(string customerId, string subscriptionId, CancellationToken ct);
    /// <summary>Portal do Stripe para trocar cartão, ver recibos e cancelar.</summary>
    Task<string> CreatePortalUrlAsync(string customerId, string returnUrl, string locale, CancellationToken ct);
}

public sealed class StripeGateway(IOptions<StripeOptions> options) : IStripeGateway
{
    private StripeClient Client => new(options.Value.SecretKey);

    public async Task<string> CreateCheckoutUrlAsync(CheckoutRequest request, CancellationToken ct)
    {
        try
        {
            return await CreateSessionAsync(request, request.CustomerId, ct);
        }
        catch (StripeException ex) when (request.CustomerId is not null && ex.StripeError?.Code == "resource_missing"
            && ex.StripeError.Param == "customer")
        {
            // Cliente apagado no painel do Stripe: abre o checkout só com o e-mail.
            return await CreateSessionAsync(request, customerId: null, ct);
        }
    }

    private async Task<string> CreateSessionAsync(CheckoutRequest request, string? customerId, CancellationToken ct)
    {
        var session = await new SessionService(Client).CreateAsync(new SessionCreateOptions
        {
            Mode = "subscription",
            // O Stripe aceita o cliente ou o e-mail, não os dois.
            Customer = customerId,
            CustomerEmail = customerId is null ? request.Email : null,
            // Em modo assinatura, o preço de cobrança única (kit) entra só na primeira fatura.
            LineItems = request.PriceIds.Select(id => new SessionLineItemOptions { Price = id, Quantity = 1 }).ToList(),
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            Metadata = request.Metadata.ToDictionary(),
            SubscriptionData = new SessionSubscriptionDataOptions { Metadata = request.Metadata.ToDictionary() },
            // "pt-BR" e "en" são códigos que o Checkout e o portal aceitam.
            Locale = request.Locale,
        }, cancellationToken: ct);
        return session.Url;
    }

    public async Task<CheckoutLink> CreatePaymentCheckoutAsync(PaymentCheckoutRequest request, CancellationToken ct)
    {
        var session = await new SessionService(Client).CreateAsync(new SessionCreateOptions
        {
            Mode = "payment",
            // Cartão (com Apple Pay e Google Pay): confirma na hora, sem pagamento pendente.
            PaymentMethodTypes = ["card"],
            CustomerEmail = request.Email,
            LineItems = request.Lines.Select(l => new SessionLineItemOptions
            {
                Quantity = l.Quantity,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "eur",
                    UnitAmount = l.UnitAmountCents,
                    ProductData = new SessionLineItemPriceDataProductDataOptions { Name = l.Name },
                },
            }).ToList(),
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            ExpiresAt = request.ExpiresAt.UtcDateTime,
            Metadata = new Dictionary<string, string> { [OrderMetadataKey] = request.OrderId.ToString() },
            Locale = request.Locale,
        }, cancellationToken: ct);
        return new CheckoutLink(session.Id, session.Url);
    }

    public const string OrderMetadataKey = "order_id";

    public async Task<StripePrice> GetPriceAsync(string priceId, CancellationToken ct)
    {
        var price = await new PriceService(Client).GetAsync(priceId, cancellationToken: ct);
        return new StripePrice(price.UnitAmount, price.Currency, price.Recurring is not null,
            ToInterval(price.Recurring), price.Active);
    }

    public async Task<SubscriptionState> GetSubscriptionAsync(string subscriptionId, CancellationToken ct)
    {
        var subscription = await new SubscriptionService(Client).GetAsync(subscriptionId, cancellationToken: ct);
        return ToState(subscription);
    }

    public async Task<BillingSummary> GetBillingAsync(string customerId, string subscriptionId, CancellationToken ct)
    {
        var subscription = await new SubscriptionService(Client).GetAsync(subscriptionId,
            new SubscriptionGetOptions { Expand = ["default_payment_method"] }, cancellationToken: ct);
        var invoices = await new InvoiceService(Client).ListAsync(
            new InvoiceListOptions { Customer = customerId, Status = "paid", Limit = 12 }, cancellationToken: ct);

        return new BillingSummary(
            subscription.DefaultPaymentMethod?.Card?.Last4,
            invoices.Data.Select(i => new InvoiceSummary(
                new DateTimeOffset(DateTime.SpecifyKind(i.Created, DateTimeKind.Utc)),
                i.AmountPaid,
                i.Currency,
                i.HostedInvoiceUrl)).ToList(),
            subscription.Items?.Data.FirstOrDefault()?.Price?.UnitAmount,
            subscription.Items?.Data.FirstOrDefault()?.Price?.Currency);
    }

    public async Task<string> CreatePortalUrlAsync(string customerId, string returnUrl, string locale, CancellationToken ct)
    {
        var session = await new global::Stripe.BillingPortal.SessionService(Client).CreateAsync(
            new global::Stripe.BillingPortal.SessionCreateOptions { Customer = customerId, ReturnUrl = returnUrl, Locale = locale },
            cancellationToken: ct);
        return session.Url;
    }

    public static SubscriptionState ToState(global::Stripe.Subscription subscription)
    {
        // Desde a API 2025-03-31, o fim do período fica nos itens da assinatura.
        var item = subscription.Items?.Data.FirstOrDefault();
        var periodEnd = item?.CurrentPeriodEnd;
        return new SubscriptionState(
            subscription.Status,
            periodEnd is { } end && end != default ? new DateTimeOffset(DateTime.SpecifyKind(end, DateTimeKind.Utc)) : null,
            subscription.CancelAtPeriodEnd,
            ToInterval(item?.Price?.Recurring));
    }

    private static BillingInterval? ToInterval(PriceRecurring? recurring) => recurring switch
    {
        { Interval: "month", IntervalCount: 1 } => BillingInterval.Month,
        { Interval: "year", IntervalCount: 1 } => BillingInterval.Year,
        _ => null,
    };
}

public static class StripeSetup
{
    public static IServiceCollection AddStripe(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StripeOptions>(configuration.GetSection("Stripe"));
        services.AddSingleton<IStripeGateway, StripeGateway>();
        return services;
    }
}
