using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Stripe;

namespace GaloIrlanda.Api.Tests.Support;

public sealed class FakeStripeGateway : IStripeGateway
{
    public const string Monthly = "price_teste";
    public const string Yearly = "price_anual";
    public const string KitMonthly = "price_kit_mensal";
    public const string KitYearly = "price_kit_anual";

    private static Dictionary<string, StripePrice> DefaultPrices() => new()
    {
        [Monthly] = new(500, "eur", IsRecurring: true, BillingInterval.Month, IsActive: true),
        [Yearly] = new(5400, "eur", IsRecurring: true, BillingInterval.Year, IsActive: true),
        [KitMonthly] = new(2000, "eur", IsRecurring: false, Interval: null, IsActive: true),
        [KitYearly] = new(1600, "eur", IsRecurring: false, Interval: null, IsActive: true),
    };

    /// <summary>Preços "do painel do Stripe"; um id ausente falha como o Stripe fora do ar.</summary>
    public Dictionary<string, StripePrice> Prices { get; private set; } = DefaultPrices();

    public Task<StripePrice> GetPriceAsync(string priceId, CancellationToken ct) =>
        Prices.TryGetValue(priceId, out var price)
            ? Task.FromResult(price)
            : Task.FromException<StripePrice>(new HttpRequestException("Stripe fora do ar"));

    public List<CheckoutRequest> Checkouts { get; } = [];
    public Dictionary<string, SubscriptionState> Subscriptions { get; } = [];

    public Task<string> CreateCheckoutUrlAsync(CheckoutRequest request, CancellationToken ct)
    {
        Checkouts.Add(request);
        return Task.FromResult($"https://checkout.stripe.test/{Checkouts.Count}");
    }

    public List<PaymentCheckoutRequest> Payments { get; } = [];
    /// <summary>Simula o Stripe fora do ar na hora de abrir o checkout da loja.</summary>
    public bool FailPayments { get; set; }

    public Task<CheckoutLink> CreatePaymentCheckoutAsync(PaymentCheckoutRequest request, CancellationToken ct)
    {
        if (FailPayments) throw new HttpRequestException("Stripe fora do ar");
        Payments.Add(request);
        return Task.FromResult(new CheckoutLink($"cs_loja_{request.OrderId:N}", $"https://checkout.stripe.test/loja/{Payments.Count}"));
    }

    public Task<SubscriptionState> GetSubscriptionAsync(string subscriptionId, CancellationToken ct) =>
        Task.FromResult(Subscriptions.GetValueOrDefault(subscriptionId)
            ?? new SubscriptionState("active", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), false));

    public BillingSummary Billing { get; set; } = new("4242", []);

    public Task<BillingSummary> GetBillingAsync(string customerId, string subscriptionId, CancellationToken ct) =>
        Task.FromResult(Billing);

    public List<(string ReturnUrl, string Locale)> Portals { get; } = [];

    public Task<string> CreatePortalUrlAsync(string customerId, string returnUrl, string locale, CancellationToken ct)
    {
        Portals.Add((returnUrl, locale));
        return Task.FromResult($"https://billing.stripe.test/{customerId}");
    }

    public void Reset()
    {
        Checkouts.Clear();
        Payments.Clear();
        FailPayments = false;
        Portals.Clear();
        Subscriptions.Clear();
        Billing = new("4242", []);
        Prices = DefaultPrices();
    }
}
