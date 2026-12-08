using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Shop;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Shop;

public sealed class ShopTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Anyone_sees_the_shop_with_member_prices()
    {
        await Create(Magnet(stock: 3, discount: 15));

        var shop = await api.CreateClient().GetFromJsonAsync<ListShopProducts.Response>("/api/public/shop/products", Json.Options, Ct);

        Assert.Empty(shop!.ShippingRates);
        var variant = Assert.Single(Assert.Single(shop.Products).Variants);
        Assert.Equal((500, 425, true), (variant.PriceCents, variant.MemberPriceCents, variant.Available));
    }

    [Fact]
    public async Task Buying_needs_an_account_and_editing_needs_an_editor()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var member = await api.CreateClientAsAsync(Roles.Member);

        var buy = await anonymous.PostAsJsonAsync("/api/account/shop/checkout", Pickup(Guid.NewGuid()), Json.Options, Ct);
        var edit = await member.PostAsJsonAsync("/api/admin/shop/products", Magnet(), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, buy.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, edit.StatusCode);
    }

    [Fact]
    public async Task A_member_pays_less_and_the_stock_is_reserved_until_paid()
    {
        var variant = await Create(Magnet(stock: 3, discount: 15));
        var (member, _) = await api.CreateMemberClientAsync();

        var order = await Buy(member, Pickup(variant, 2));

        var payment = Assert.Single(api.Stripe.Payments);
        Assert.Equal((425L, 2), (payment.Lines[0].UnitAmountCents, payment.Lines[0].Quantity));
        Assert.Equal(1, await Stock(variant));
        Assert.Empty((await MyOrders(member))!);

        await Webhook(StripeWebhooks.ShopCheckout("evt_1", order));
        await Webhook(StripeWebhooks.ShopCheckout("evt_1", order));

        var paid = Assert.Single((await MyOrders(member))!);
        Assert.Equal((OrderStatus.Paid, 850), (paid.Status, paid.TotalCents));
        Assert.Equal(1, await Stock(variant));
    }

    [Fact]
    public async Task Without_a_paid_subscription_the_price_is_full_and_an_unpaid_checkout_gives_stock_back()
    {
        var variant = await Create(Magnet(stock: 1, discount: 15));
        var (late, _) = await api.CreateMemberClientAsync(active: false);

        var order = await Buy(late, Pickup(variant));
        Assert.Equal(500, api.Stripe.Payments[0].Lines[0].UnitAmountCents);
        var soldOut = await late.PostAsJsonAsync("/api/account/shop/checkout", Pickup(variant), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, soldOut.StatusCode);

        await Webhook(StripeWebhooks.ShopCheckout("evt_2", order, "checkout.session.expired", "unpaid"));
        await Webhook(StripeWebhooks.ShopCheckout("evt_3", order, "checkout.session.expired", "unpaid"));

        Assert.Equal(1, await Stock(variant));
    }

    [Fact]
    public async Task The_cron_releases_a_checkout_whose_expiry_never_arrived()
    {
        var variant = await Create(Magnet(stock: 2));
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        await Buy(buyer, Pickup(variant, 2));
        api.Clock.Advance(TimeSpan.FromHours(26));
        var cron = api.CreateClient();
        cron.DefaultRequestHeaders.Add("X-Internal-Secret", "segredo-de-teste");

        var tick = await cron.PostAsync("/internal/cron/tick", null, Ct);

        Assert.Equal(HttpStatusCode.OK, tick.StatusCode);
        Assert.Equal(2, await Stock(variant));
    }

    [Fact]
    public async Task The_app_gets_the_checkout_back_to_itself()
    {
        var variant = await Create(Magnet(stock: 2));
        var buyer = await api.CreateClientAsAsync(Roles.Member);

        await Buy(buyer, Pickup(variant));
        await Buy(buyer, Pickup(variant) with { Client = "native" });

        Assert.EndsWith("/shop/thanks", api.Stripe.Payments[0].SuccessUrl);
        Assert.Equal("galoirlanda://checkout-return?paid=1", api.Stripe.Payments[1].SuccessUrl);
        Assert.Equal("galoirlanda://checkout-return", api.Stripe.Payments[1].CancelUrl);
    }

    [Fact]
    public async Task A_stripe_failure_reserves_nothing()
    {
        var variant = await Create(Magnet(stock: 2));
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        api.Stripe.FailPayments = true;

        var response = await buyer.PostAsJsonAsync("/api/account/shop/checkout", Pickup(variant), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(2, await Stock(variant));
        await using var db = api.CreateDbContext();
        Assert.False(await db.Orders.AnyAsync(Ct));
    }

    [Fact]
    public async Task Post_needs_a_fee_and_an_irish_address()
    {
        var variant = await Create(Magnet(stock: 5));
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        var address = new StartShopCheckout.Address("Maria", "1 Main Street", null, "Dublin", "Dublin", "d02x285");
        var post = new StartShopCheckout.Request([new(variant, 1)], DeliveryMethod.Post, address);

        var noFee = await buyer.PostAsJsonAsync("/api/account/shop/checkout", post, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, noFee.StatusCode);

        var editor = await api.CreateClientAsAsync(Roles.Editor);
        await editor.PutAsJsonAsync("/api/admin/shop/settings", new ShopSettings.Request([new(100, 450)]), Ct);
        var abroad = await buyer.PostAsJsonAsync("/api/account/shop/checkout",
            post with { Address = address with { Eircode = "SW1A 1AA" } }, Json.Options, Ct);
        Assert.Contains("eircode", await abroad.Content.ReadAsStringAsync(Ct));

        await Buy(buyer, post);

        Assert.Equal(450, api.Stripe.Payments[0].Lines[^1].UnitAmountCents);
        await using var db = api.CreateDbContext();
        var order = await db.Orders.SingleAsync(Ct);
        Assert.Equal(("D02 X285", 950), (order.Eircode, order.TotalCents));
        Assert.False(await db.AuditEntries.AnyAsync(a => a.EntityType == "order", Ct));
    }

    [Theory]
    [InlineData("en", "Name must not be empty.", "Town must not be empty.")]
    [InlineData("pt-BR", "Nome deve ser informado.", "Cidade deve ser informado.")]
    public async Task Empty_address_fields_are_named_like_on_the_screen(string language, string name, string town)
    {
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        buyer.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);
        var address = new StartShopCheckout.Address("", "1 Main Street", null, "", "Dublin", "D02 X285");

        var response = await buyer.PostAsJsonAsync("/api/account/shop/checkout",
            new StartShopCheckout.Request([new(Guid.NewGuid(), 1)], DeliveryMethod.Post, address), Json.Options, Ct);

        var problem = (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct))!;
        Assert.Equal(name, Assert.Single(problem.Errors["name"]));
        Assert.Equal(town, Assert.Single(problem.Errors["town"]));
    }

    [Fact]
    public async Task Postage_follows_the_weight_with_the_packaging()
    {
        var variant = await Create(Magnet(stock: 10, weight: 200));
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        await editor.PutAsJsonAsync("/api/admin/shop/settings", new ShopSettings.Request([new(500, 700), new(100, 100)]), Ct);
        // Gravar de novo troca o preço de uma faixa e tira a que sumiu.
        await editor.PutAsJsonAsync("/api/admin/shop/settings", new ShopSettings.Request([new(500, 700), new(250, 550)]), Ct);
        var settings = await editor.GetFromJsonAsync<ShopSettings.Response>("/api/admin/shop/settings", Ct);
        Assert.Equal([new(250, 550), new(500, 700)], settings!.ShippingRates);
        var address = new StartShopCheckout.Address("Maria", "1 Main Street", null, "Dublin", "Dublin", "D02 X285");
        StartShopCheckout.Request Post(int quantity) => new([new(variant, quantity)], DeliveryMethod.Post, address);

        await Buy(buyer, Post(1));
        await Buy(buyer, Post(2));
        var heavy = await buyer.PostAsJsonAsync("/api/account/shop/checkout", Post(3), Json.Options, Ct);

        // 200 g + 50 de embalagem cabe em 250; 450 g vai para a de 500; 650 g não vai.
        Assert.Equal([550, 700], api.Stripe.Payments.Select(p => (int)p.Lines[^1].UnitAmountCents));
        Assert.Contains("delivery", await heavy.Content.ReadAsStringAsync(Ct));
        Assert.Equal(7, await Stock(variant));
    }

    [Fact]
    public async Task Two_rates_cannot_share_a_weight()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var response = await editor.PutAsJsonAsync("/api/admin/shop/settings",
            new ShopSettings.Request([new(250, 550), new(250, 700)]), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Made_to_order_sells_only_while_a_batch_is_open_and_extends_once()
    {
        var variant = await Create(Magnet(stock: 0, kind: ProductKind.Batch));
        var buyer = await api.CreateClientAsAsync(Roles.Member);
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var product = (await editor.GetFromJsonAsync<List<ListProducts.Item>>("/api/admin/shop/products", Json.Options, Ct))![0].Id;
        var closed = await buyer.PostAsJsonAsync("/api/account/shop/checkout", Pickup(variant), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, closed.StatusCode);

        var opened = await editor.PostAsJsonAsync($"/api/admin/shop/products/{product}/batches",
            new OpenBatch.Request(api.Clock.GetUtcNow().AddDays(10), 20), Ct);
        var batch = (await opened.Content.ReadFromJsonAsync<OpenBatch.Response>(Ct))!;
        var order = await Buy(buyer, Pickup(variant, 3));
        await Webhook(StripeWebhooks.ShopCheckout("evt_4", order));

        var shop = await buyer.GetFromJsonAsync<ListShopProducts.Response>("/api/public/shop/products", Json.Options, Ct);
        Assert.Equal(3, shop!.Products[0].Batch!.Ordered);

        var extend = new UpdateBatch.Request(BatchStatus.Open, batch.Version, api.Clock.GetUtcNow().AddDays(20));
        var first = await editor.PutAsJsonAsync($"/api/admin/shop/batches/{batch.Id}", extend, Json.Options, Ct);
        var version = (await first.Content.ReadFromJsonAsync<UpdateBatch.Response>(Ct))!.Version;
        var second = await editor.PutAsJsonAsync($"/api/admin/shop/batches/{batch.Id}",
            extend with { Version = version, ClosesAt = api.Clock.GetUtcNow().AddDays(30) }, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task The_admin_delivers_the_order_and_only_then_can_the_buyer_delete_the_account()
    {
        var variant = await Create(Magnet(stock: 2));
        var (buyer, userId) = await api.CreateClientWithUserAsync(Roles.Member);
        await Webhook(StripeWebhooks.ShopCheckout("evt_5", await Buy(buyer, Pickup(variant))));
        var blocked = await buyer.GetFromJsonAsync<GetAccountDeletion.Response>("/api/account/deletion", Ct);
        Assert.NotNull(blocked!.Blocker);

        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var orders = await editor.GetFromJsonAsync<PagedResponse<ListOrders.Item>>("/api/admin/shop/orders", Json.Options, Ct);
        var order = Assert.Single(orders!.Items);
        var delivered = await editor.PutAsJsonAsync($"/api/admin/shop/orders/{order.Id}/status",
            new SetOrderStatus.Request(OrderStatus.Fulfilled, order.Version), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, delivered.StatusCode);
        var after = await buyer.GetFromJsonAsync<GetAccountDeletion.Response>("/api/account/deletion", Ct);
        Assert.Null(after!.Blocker);
        var export = await buyer.GetStringAsync("/api/account/export", Ct);
        Assert.Contains("Ímã", export);
    }

    [Fact]
    public async Task Saving_validates_and_keeps_sold_variants()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var bad = await editor.PostAsJsonAsync("/api/admin/shop/products", Magnet(discount: 100), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        await Create(Magnet());
        var product = (await editor.GetFromJsonAsync<List<ListProducts.Item>>("/api/admin/shop/products", Json.Options, Ct))![0];
        var changed = Magnet() with { Version = product.Version, Variants = [new(null, "Grande", "Large", 900, 1, 0, true, null)] };

        var saved = await editor.PutAsJsonAsync($"/api/admin/shop/products/{product.Id}", changed, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var variants = (await editor.GetFromJsonAsync<List<ListProducts.Item>>("/api/admin/shop/products", Json.Options, Ct))![0].Variants;
        Assert.Equal(2, variants.Count);
        Assert.Equal("Grande", Assert.Single(variants, v => v.IsActive).Label);
    }

    private static SaveProduct.Request Magnet(int stock = 10, short discount = 0, ProductKind kind = ProductKind.Stock, int weight = 10) =>
        new("Ímã de geladeira", "Fridge magnet", null, null, null, kind, discount, weight, 0, true,
            [new(null, "Único", "One size", 500, stock, 0, true, null)], null);

    private static StartShopCheckout.Request Pickup(Guid variant, int quantity = 1) =>
        new([new(variant, quantity)], DeliveryMethod.Pickup);

    private async Task<Guid> Create(SaveProduct.Request product)
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var response = await editor.PostAsJsonAsync("/api/admin/shop/products", product, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<SaveProduct.Response>(Ct))!.Id;
        await using var db = api.CreateDbContext();
        return await db.ProductVariants.Where(v => v.ProductId == id).Select(v => v.Id).SingleAsync(Ct);
    }

    private async Task<Guid> Buy(HttpClient client, StartShopCheckout.Request request)
    {
        var response = await client.PostAsJsonAsync("/api/account/shop/checkout", request, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartShopCheckout.Response>(Ct))!.OrderId;
    }

    private Task<List<ListMyOrders.Item>?> MyOrders(HttpClient client) =>
        client.GetFromJsonAsync<List<ListMyOrders.Item>>("/api/account/shop/orders", Json.Options, Ct);

    private async Task Webhook(object stripeEvent)
    {
        var response = await api.CreateClient().SendAsync(StripeWebhooks.Request(stripeEvent), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<int> Stock(Guid variant)
    {
        await using var db = api.CreateDbContext();
        return await db.ProductVariants.Where(v => v.Id == variant).Select(v => v.Stock).SingleAsync(Ct);
    }
}
