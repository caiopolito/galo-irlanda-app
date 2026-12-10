using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Membership;

public sealed class AppleMembershipTests(ApiFactory api) : IAsyncLifetime
{
    private const string Monthly = "com.galoirlanda.app.member.monthly";
    private const string Yearly = "com.galoirlanda.app.member.yearly";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin", IsActive = true });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Buying_in_the_app_makes_a_member()
    {
        var (client, userId) = await Account();
        var before = await Offer(client);
        Assert.Equal([Monthly, Yearly], before.ProductIds);
        Assert.Equal((userId, (string?)null, false), (before.AccountToken, before.Blocker, before.ManagedByApple));

        var response = await Send(client, Purchase(userId, product: Yearly, days: 365));
        await Send(client, Purchase(userId, product: Yearly, days: 365));

        var state = (await response.Content.ReadFromJsonAsync<MembershipState>(Json.Options, Ct))!;
        Assert.Equal(("active", true, BillingInterval.Year), (state.Status, state.IsActive, state.Interval));
        await using var db = api.CreateDbContext();
        var subscription = await db.Subscriptions.SingleAsync(Ct);
        Assert.Equal((SubscriptionStore.Apple, "1000", (string?)null),
            (subscription.Store, subscription.AppleOriginalTransactionId, subscription.StripeCustomerId));
        Assert.True(await db.Members.AnyAsync(m => m.UserId == userId, Ct));
        Assert.True(await db.UserRoles.AnyAsync(r => r.UserId == userId && r.Role == Roles.Member, Ct));
        var after = await Offer(client);
        Assert.NotNull(after.Blocker);
        Assert.True(after.ManagedByApple);
    }

    [Fact]
    public async Task Only_a_signed_in_account_buys()
    {
        var anonymous = await api.CreateClientAsAsync(null);

        var get = await anonymous.GetAsync("/api/account/membership/apple", Ct);
        var post = await Send(anonymous, Purchase(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
    }

    [Fact]
    public async Task What_apple_did_not_sign_for_us_is_refused()
    {
        var (client, userId) = await Account();
        var good = Purchase(userId);

        string[] refused =
        [
            "nada", "", new AppStoreSigner().Sign(good), AppStoreSigner.Apple.Sign(good)[..^4] + "AAAA",
            AppStoreSigner.Apple.Sign(good with { BundleId = "com.outro.app" }),
            AppStoreSigner.Apple.Sign(good with { ProductId = "outro.produto" }),
            AppStoreSigner.Apple.Sign(good with { Environment = "Xcode" }),
            AppStoreSigner.Apple.Sign(good with { ExpiresDate = Millis(-1) }),
            AppStoreSigner.Apple.Sign(good with { AppAccountToken = Guid.NewGuid().ToString() }),
        ];

        foreach (var signed in refused)
        {
            var response = await client.PostAsJsonAsync("/api/account/membership/apple",
                new SyncApplePurchase.Request(signed), Ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        await using var db = api.CreateDbContext();
        Assert.False(await db.Subscriptions.AnyAsync(Ct));
    }

    [Fact]
    public async Task Notifications_follow_renewal_cancelling_billing_failure_and_refund()
    {
        var (client, userId) = await Account();
        await Send(client, Purchase(userId));

        await Notify(Purchase(userId), autoRenew: 0);
        Assert.Equal(("active", true), await Mirror());

        await Notify(Purchase(userId, days: 60), autoRenew: 1);
        Assert.Equal(("active", false), await Mirror());

        await PeriodEnded(daysAgo: 2);
        await Notify(Purchase(userId, days: -1), autoRenew: 1, retrying: true);
        Assert.Equal(("past_due", false), await Mirror());

        await Notify(Purchase(userId, days: 30) with { RevocationDate = Millis(0) }, autoRenew: 0);
        Assert.Equal("canceled", (await Mirror()).Status);
    }

    [Fact]
    public async Task An_older_notification_or_period_changes_nothing()
    {
        var (client, userId) = await Account();
        var first = Purchase(userId, days: 30);
        await Send(client, first);
        await Notify(Purchase(userId, days: 60), autoRenew: 1);

        await Send(client, first);
        await Notify(Purchase(userId, days: 60), autoRenew: 0, signedAt: Millis(-2));

        Assert.Equal(("active", false), await Mirror());
    }

    [Fact]
    public async Task The_notification_alone_makes_the_member_and_forged_ones_are_refused()
    {
        var (_, userId) = await Account();
        var forged = await api.CreateClient().PostAsJsonAsync("/app-store/notifications",
            new AppStoreNotifications.Body(Notification(new AppStoreSigner(), Purchase(userId), 1, false, Millis(0))), Ct);

        var real = await Notify(Purchase(userId), autoRenew: 1);

        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(HttpStatusCode.OK, real.StatusCode);
        Assert.Equal(("active", false), await Mirror());
    }

    [Fact]
    public async Task The_cron_ends_a_subscription_whose_notice_never_arrived()
    {
        var (client, userId) = await Account();
        await Send(client, Purchase(userId, days: 30));
        await PeriodEnded(daysAgo: 4);
        var cron = api.CreateClient();
        cron.DefaultRequestHeaders.Add("X-Internal-Secret", "segredo-de-teste");

        var tick = await cron.PostAsync("/internal/cron/tick", null, Ct);

        Assert.Equal(HttpStatusCode.OK, tick.StatusCode);
        Assert.Equal("canceled", (await Mirror()).Status);
    }

    [Fact]
    public async Task Deleting_warns_about_apple_billing_and_a_new_account_can_restore()
    {
        var (client, userId) = await Account();
        await Send(client, Purchase(userId));
        var check = (await client.GetFromJsonAsync<GetAccountDeletion.Response>("/api/account/deletion", Ct))!;
        Assert.Equal(((string?)null, true), (check.Blocker, check.AppleStillBilling));
        await using (var db = api.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == userId, Ct);
            user.Status = UserStatus.Erased;
            user.ErasedAt = api.Clock.GetUtcNow();
            user.Email = "erased@invalid";
            await db.SaveChangesAsync(Ct);
        }
        var (other, otherId) = await Account();

        var restored = await Send(other, Purchase(userId));

        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        await using var after = api.CreateDbContext();
        Assert.Equal(otherId, (await after.Subscriptions.SingleAsync(Ct)).UserId);
        Assert.True(await after.Members.AnyAsync(m => m.UserId == otherId, Ct));
    }

    // Uma conta que ainda não é de sócio (o auxiliar de teste exige um papel).
    private Task<(HttpClient Client, Guid UserId)> Account() => api.CreateClientWithUserAsync(Roles.Editor);

    // O relógio falso é um só para a suíte e não volta: em vez de avançá-lo, o período é que envelhece.
    private async Task PeriodEnded(int daysAgo)
    {
        await using var db = api.CreateDbContext();
        var subscription = await db.Subscriptions.SingleAsync(Ct);
        subscription.CurrentPeriodEnd = api.Clock.GetUtcNow().AddDays(-daysAgo);
        await db.SaveChangesAsync(Ct);
    }

    private sealed record Transaction(
        string OriginalTransactionId, string ProductId, string BundleId, string Environment, long ExpiresDate,
        long? RevocationDate, long SignedDate, string AppAccountToken);

    private long Millis(int days) => api.Clock.GetUtcNow().AddDays(days).ToUnixTimeMilliseconds();

    private Transaction Purchase(Guid userId, string product = Monthly, int days = 30) =>
        new("1000", product, "com.galoirlanda.app", "Sandbox", Millis(days), null, Millis(0), userId.ToString());

    private Task<HttpResponseMessage> Send(HttpClient client, Transaction transaction) =>
        client.PostAsJsonAsync("/api/account/membership/apple",
            new SyncApplePurchase.Request(AppStoreSigner.Apple.Sign(transaction)), Ct);

    private static string Notification(
        AppStoreSigner signer, Transaction transaction, int autoRenew, bool retrying, long signedAt) =>
        signer.Sign(new
        {
            notificationType = "DID_RENEW",
            signedDate = signedAt,
            data = new
            {
                signedTransactionInfo = signer.Sign(transaction),
                signedRenewalInfo = signer.Sign(new { autoRenewStatus = autoRenew, isInBillingRetryPeriod = retrying }),
            },
        });

    private Task<HttpResponseMessage> Notify(
        Transaction transaction, int autoRenew, bool retrying = false, long? signedAt = null) =>
        api.CreateClient().PostAsJsonAsync("/app-store/notifications", new AppStoreNotifications.Body(
            Notification(AppStoreSigner.Apple, transaction, autoRenew, retrying, signedAt ?? Millis(0))), Ct);

    private async Task<GetAppleMembership.Response> Offer(HttpClient client) =>
        (await client.GetFromJsonAsync<GetAppleMembership.Response>("/api/account/membership/apple", Ct))!;

    private async Task<(string Status, bool Cancels)> Mirror()
    {
        await using var db = api.CreateDbContext();
        var subscription = await db.Subscriptions.SingleAsync(Ct);
        return (subscription.Status, subscription.CancelAtPeriodEnd);
    }
}
