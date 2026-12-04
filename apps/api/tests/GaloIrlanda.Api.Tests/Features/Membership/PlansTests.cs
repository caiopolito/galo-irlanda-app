using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Landing;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Integrations.Stripe;
using GaloIrlanda.Api.Integrations.Turnstile;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GaloIrlanda.Api.Tests.Features.Membership;

/// <summary>As quatro tarifas: preços, checkout, o que fica gravado depois de pagar e a volta de quem já foi sócio.</summary>
public sealed class PlansTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
        await api.SeedAsync(new SiteSettings { MembershipFeeCents = 1500, KitContents = "Caneca e adesivo" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task<HttpResponseMessage> Send(object stripeEvent) =>
        api.CreateClient().SendAsync(StripeWebhooks.Request(stripeEvent), Ct);

    private async Task<HttpResponseMessage> Checkout(MembershipPlan? plan, string email = "maria@teste.local") =>
        await (await api.CreateClientAsAsync(role: null)).PostAsJsonAsync("/api/public/membership/checkout",
            new StartCheckout.Request("Maria da Silva", email, "DUB", "+353 85 123 4567", null, plan), Json.Options, Ct);

    private async Task<ListMembershipPlans.Response> Plans() =>
        (await api.CreateClient().GetFromJsonAsync<ListMembershipPlans.Response>(
            "/api/public/membership/plans", Json.Options, Ct))!;

    [Fact]
    public async Task Plans_come_with_the_prices_charged_by_stripe()
    {
        var plans = await Plans();

        Assert.True(plans.CheckoutAvailable);
        Assert.Equal("EUR", plans.Currency);
        Assert.Equal("Caneca e adesivo", plans.KitContents);
        Assert.Equal(
            [
                (MembershipPlan.Monthly, 500L, (long?)null),
                (MembershipPlan.MonthlyKit, 500L, 2000L),
                (MembershipPlan.Yearly, 5400L, null),
                (MembershipPlan.YearlyKit, 5400L, 1600L),
            ],
            plans.Plans.Select(p => (p.Plan, p.RecurringCents!.Value, p.KitCents)));
    }

    [Fact]
    public async Task A_kit_price_that_would_recur_takes_the_kit_plan_off_sale()
    {
        api.Stripe.Prices[FakeStripeGateway.KitMonthly] = new StripePrice(2000, "eur", true, BillingInterval.Month, true);

        var plans = await Plans();

        Assert.DoesNotContain(plans.Plans, p => p.Plan == MembershipPlan.MonthlyKit);
        var response = await Checkout(MembershipPlan.MonthlyKit);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains("plan", problem!.Errors.Keys);
        Assert.Empty(api.Stripe.Checkouts);
    }

    [Fact]
    public async Task Plans_and_checkout_answer_503_when_the_monthly_price_cannot_be_read()
    {
        api.Stripe.Prices.Clear();

        var plans = await api.CreateClient().GetAsync("/api/public/membership/plans", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, plans.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Checkout(MembershipPlan.Monthly)).StatusCode);
    }

    [Theory]
    [InlineData(null, new[] { FakeStripeGateway.Monthly }, "monthly")]
    [InlineData(MembershipPlan.Monthly, new[] { FakeStripeGateway.Monthly }, "monthly")]
    [InlineData(MembershipPlan.MonthlyKit, new[] { FakeStripeGateway.Monthly, FakeStripeGateway.KitMonthly }, "monthly_kit")]
    [InlineData(MembershipPlan.Yearly, new[] { FakeStripeGateway.Yearly }, "yearly")]
    [InlineData(MembershipPlan.YearlyKit, new[] { FakeStripeGateway.Yearly, FakeStripeGateway.KitYearly }, "yearly_kit")]
    public async Task Checkout_charges_the_prices_of_the_chosen_plan(MembershipPlan? plan, string[] prices, string metadata)
    {
        Assert.Equal(HttpStatusCode.OK, (await Checkout(plan)).StatusCode);

        var checkout = Assert.Single(api.Stripe.Checkouts);
        Assert.Equal(prices, checkout.PriceIds);
        Assert.Equal(metadata, checkout.Metadata["plan"]);
        Assert.Null(checkout.CustomerId);
        Assert.Equal($"https://site.teste/seja-socio/dados?tarifa={metadata}&cancelado=1", checkout.CancelUrl);
    }

    [Fact]
    public async Task Checkout_requires_a_valid_phone()
    {
        var client = await api.CreateClientAsAsync(role: null);
        Task<HttpResponseMessage> Pay(string? phone) => client.PostAsJsonAsync("/api/public/membership/checkout",
            new StartCheckout.Request("Maria", "maria@teste.local", "DUB", phone, null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, (await Pay(null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Pay("12345")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Pay("+353 85 123 4567")).StatusCode);
        Assert.Equal("+353851234567", Assert.Single(api.Stripe.Checkouts).Metadata["phone"]);
    }

    [Fact]
    public async Task Checkout_without_signing_in_refuses_an_email_that_has_an_account()
    {
        await api.SeedAsync(new User { Email = "conta@teste.local", DisplayName = "Conta" });

        var response = await Checkout(MembershipPlan.Monthly, "CONTA@teste.local");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(api.Stripe.Checkouts);
    }

    [Theory]
    [InlineData(TurnstileResult.Rejected, HttpStatusCode.BadRequest)]
    [InlineData(TurnstileResult.Unavailable, HttpStatusCode.ServiceUnavailable)]
    public async Task Anonymous_checkout_needs_to_pass_turnstile(TurnstileResult result, HttpStatusCode expected)
    {
        api.Turnstile.Result = result;

        Assert.Equal(expected, (await Checkout(MembershipPlan.Monthly)).StatusCode);
        Assert.Empty(api.Stripe.Checkouts);
    }

    [Fact]
    public async Task Signed_in_account_pays_with_its_own_data()
    {
        var (client, userId) = await api.CreateClientWithUserAsync(Roles.Editor);
        await using (var db = api.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == userId, Ct);
            (user.FullName, user.Phone) = ("Nome da Conta", "+5531999998888");
            await db.SaveChangesAsync(Ct);
        }
        api.Turnstile.Result = TurnstileResult.Rejected; // logado não passa por ele

        var response = await client.PostAsJsonAsync("/api/public/membership/checkout",
            new StartCheckout.Request("Outro Nome", "outro@teste.local", "DUB", null, null, Newsletter: true), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var checkout = Assert.Single(api.Stripe.Checkouts);
        await using var after = api.CreateDbContext();
        Assert.Equal((await after.Users.SingleAsync(u => u.Id == userId, Ct)).Email, checkout.Email);
        Assert.Equal(("Nome da Conta", "+5531999998888", "true"),
            (checkout.Metadata["full_name"], checkout.Metadata["phone"], checkout.Metadata["newsletter"]));
    }

    [Fact]
    public async Task Newsletter_ticked_on_the_checkout_is_recorded_after_payment()
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1", newsletter: true));

        await using var db = api.CreateDbContext();
        Assert.Equal(api.Clock.GetUtcNow(), (await db.Users.SingleAsync(Ct)).NewsletterConsentedAt);
    }

    [Fact]
    public async Task Returning_member_keeps_the_same_stripe_customer_when_signed_in()
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1"));
        await Send(StripeWebhooks.SubscriptionUpdated("evt_2", "sub_1", "canceled", created: 1_793_000_100));
        Guid userId;
        await using (var db = api.CreateDbContext()) userId = (await db.Users.SingleAsync(Ct)).Id;
        var client = await api.CreateClientAsAsync(role: null);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HeaderName, $"{userId}:socio");

        var response = await client.PostAsJsonAsync("/api/public/membership/checkout",
            new StartCheckout.Request("Maria", "maria@teste.local", "DUB", "+353 85 123 4567", null, MembershipPlan.Yearly),
            Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("cus_sub_1", Assert.Single(api.Stripe.Checkouts).CustomerId);
    }

    [Theory]
    [InlineData("past_due")]
    [InlineData("unpaid")]
    [InlineData("paused")]
    public async Task Member_with_an_open_subscription_cannot_open_a_second_one(string status)
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1"));
        await Send(StripeWebhooks.SubscriptionUpdated("evt_2", "sub_1", status, created: 1_793_000_100));

        var response = await Checkout(MembershipPlan.Monthly);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(api.Stripe.Checkouts);
    }

    [Fact]
    public async Task Paid_kit_plan_creates_one_kit_order()
    {
        var paid = StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1", plan: "monthly_kit");

        await Send(paid);
        await Send(paid);

        await using var db = api.CreateDbContext();
        var order = await db.KitOrders.SingleAsync(Ct);
        Assert.Equal("cs_evt_1", order.StripeCheckoutSessionId);
        Assert.Null(order.DeliveredAt);
        Assert.Equal((await db.Members.SingleAsync(Ct)).UserId, order.UserId);
    }

    [Fact]
    public async Task Plan_without_kit_creates_no_order()
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1", plan: "yearly"));

        await using var db = api.CreateDbContext();
        Assert.False(await db.KitOrders.AnyAsync(Ct));
    }

    [Fact]
    public async Task Kit_paid_with_a_slow_method_is_ordered_only_when_the_money_arrives()
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1",
            plan: "yearly_kit", paymentStatus: "unpaid", sessionId: "cs_lento"));
        await using (var db = api.CreateDbContext()) Assert.False(await db.KitOrders.AnyAsync(Ct));

        await Send(StripeWebhooks.CheckoutCompleted("evt_2", "maria@teste.local", "Maria", "sub_1",
            plan: "yearly_kit", type: "checkout.session.async_payment_succeeded", sessionId: "cs_lento"));

        await using var after = api.CreateDbContext();
        Assert.Equal("cs_lento", (await after.KitOrders.SingleAsync(Ct)).StripeCheckoutSessionId);
        Assert.Single(await after.Subscriptions.ToListAsync(Ct));
    }

    [Fact]
    public async Task Yearly_subscription_keeps_its_interval_and_period_end()
    {
        var yearEnd = new DateTimeOffset(2027, 11, 1, 12, 0, 0, TimeSpan.Zero);
        api.Stripe.Subscriptions["sub_1"] = new SubscriptionState("active", yearEnd, false, BillingInterval.Year);

        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1", plan: "yearly"));

        await using var db = api.CreateDbContext();
        var subscription = await db.Subscriptions.SingleAsync(Ct);
        Assert.Equal(BillingInterval.Year, subscription.BillingInterval);
        Assert.Equal(yearEnd, subscription.CurrentPeriodEnd);
    }

    [Fact]
    public async Task Changing_the_interval_in_stripe_updates_the_mirror()
    {
        await Send(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1"));

        await Send(StripeWebhooks.SubscriptionUpdated("evt_2", "sub_1", "active", created: 1_793_000_100, interval: "year"));

        await using var db = api.CreateDbContext();
        Assert.Equal(BillingInterval.Year, (await db.Subscriptions.SingleAsync(Ct)).BillingInterval);
    }

    [Fact]
    public async Task Billing_shows_the_amount_actually_charged_and_the_kit()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        await api.SeedAsync(new KitOrder
        {
            UserId = userId, StripeCheckoutSessionId = "cs_1", PurchasedAt = api.Clock.GetUtcNow(),
        });
        api.Stripe.Billing = new BillingSummary("4242", [], RecurringAmountCents: 5400, Currency: "eur");

        var billing = await member.GetFromJsonAsync<GetBilling.Response>("/api/socio/billing", Json.Options, Ct);

        Assert.Equal(5400, billing!.FeeCents);
        Assert.Equal("EUR", billing.Currency);
        Assert.Equal(BillingInterval.Month, billing.Membership.Interval);
        Assert.NotNull(billing.Kit);
        Assert.Null(billing.Kit.DeliveredAt);
    }

    [Fact]
    public async Task Landing_shows_the_stripe_monthly_price_and_falls_back_to_the_settings()
    {
        var landing = await api.CreateClient().GetFromJsonAsync<GetLanding.Response>("/api/public/landing", Json.Options, Ct);
        Assert.Equal(500, landing!.Settings.MembershipFeeCents);

        api.Stripe.Prices.Clear();
        api.Services.GetRequiredService<PlanCatalog>().Clear();

        var offline = await api.CreateClient().GetFromJsonAsync<GetLanding.Response>("/api/public/landing", Json.Options, Ct);
        Assert.Equal(1500, offline!.Settings.MembershipFeeCents);
    }

    [Fact]
    public void Old_single_price_setting_still_sells_the_monthly_plan()
    {
        var old = new StripeOptions { SecretKey = "sk", WebhookSecret = "whsec", PriceId = "price_antigo" };
        var current = new StripeOptions { PriceId = "price_antigo", Prices = new() { Monthly = "price_novo" } };

        Assert.True(old.IsConfigured);
        Assert.Equal("price_antigo", old.MonthlyPriceId);
        Assert.Equal("price_novo", current.MonthlyPriceId);
    }
}
