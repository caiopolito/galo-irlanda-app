using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Integrations.AppStore;
using GaloIrlanda.Api.Integrations.Stripe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Membership;

public enum ApplePurchaseResult { Applied, NotYours, Expired }

/// <summary>
/// Leva uma transação assinada pela Apple para o espelho da assinatura (ADR 0044). Vale para o que o app manda
/// depois de comprar e para os avisos da Apple. A situação sai das datas da transação, não do nome do aviso.
/// </summary>
public sealed class AppleMemberships(
    AppDbContext db, ProvisionMember provision, MemberWallet wallet, IOptions<AppStoreOptions> options,
    TimeProvider clock)
{
    /// <param name="signedAt">Quando a Apple assinou: o que chegar fora de ordem não desfaz o mais novo.</param>
    /// <param name="signedIn">Quem mandou pelo app; <c>null</c> nos avisos da Apple.</param>
    public async Task<ApplePurchaseResult> ApplyAsync(
        AppStoreTransaction transaction, AppStoreRenewal? renewal, DateTimeOffset signedAt, Guid? signedIn,
        CancellationToken ct)
    {
        var originalId = transaction.OriginalTransactionId!;
        var expires = DateTimeOffset.FromUnixTimeMilliseconds(transaction.ExpiresDate!.Value);
        var status = transaction.RevocationDate is not null ? "canceled"
            : expires > clock.GetUtcNow() ? "active"
            : renewal?.IsInBillingRetryPeriod == true ? "past_due"
            : "canceled";
        var interval = transaction.ProductId == options.Value.YearlyProductId ? BillingInterval.Year : BillingInterval.Month;
        // O app marca a compra com o id da conta (`appAccountToken`).
        Guid? buyer = Guid.TryParse(transaction.AppAccountToken, out var token) ? token : null;

        var mirror = await db.Subscriptions.FirstOrDefaultAsync(s => s.AppleOriginalTransactionId == originalId, ct);
        var owner = mirror?.UserId ?? buyer;
        if (signedIn is { } me && owner != me)
        {
            // Só passa para outra conta a compra de uma conta excluída (a Apple continua cobrando).
            if (!await db.Users.AnyAsync(u => u.Id == owner && u.Status == UserStatus.Erased, ct))
                return ApplePurchaseResult.NotYours;
            owner = me;
        }

        if (mirror is null || mirror.UserId != owner)
        {
            if (status == "canceled") return ApplePurchaseResult.Expired;
            var user = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == owner && u.Status != UserStatus.Erased, ct);
            if (user is null) return ApplePurchaseResult.NotYours;

            if (mirror is not null) db.Entry(mirror).Property(s => s.UserId).CurrentValue = user.Id;
            await provision.RunAsync(new ProvisionMember.Input(
                Email: user.Email,
                FullName: user.FullName ?? user.DisplayName,
                CityCode: user.CityCode ?? "DUB",
                Phone: user.Phone,
                ReferralCode: null,
                StripeCustomerId: null,
                StripeSubscriptionId: null,
                Subscription: new SubscriptionState(status, expires, renewal?.AutoRenewStatus == 0, interval),
                EventAt: signedAt,
                AppleOriginalTransactionId: originalId), ct);
            await wallet.SyncAsync(user.Id, ct);
            return ApplePurchaseResult.Applied;
        }

        // Transação de um período anterior ou aviso mais velho que o que já temos: não mexe.
        if (expires < mirror.CurrentPeriodEnd || signedAt < mirror.LastEventAt) return ApplePurchaseResult.Applied;

        mirror.Status = status;
        mirror.CurrentPeriodEnd = expires;
        mirror.BillingInterval = interval;
        if (renewal is not null) mirror.CancelAtPeriodEnd = renewal.AutoRenewStatus == 0;
        mirror.LastEventAt = signedAt;
        await db.SaveChangesAsync(ct);
        await wallet.SyncAsync(mirror.UserId, ct);
        return ApplePurchaseResult.Applied;
    }

    /// <summary>Se o aviso de que acabou se perder, a mensalidade não fica em dia para sempre. Chamado pelo cron.</summary>
    public async Task ExpireStaleAsync(CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow().AddDays(-3);
        var stale = await db.Subscriptions
            .Where(s => s.Store == SubscriptionStore.Apple && Subscription.ActiveStatuses.Contains(s.Status)
                && s.CurrentPeriodEnd < cutoff)
            .ToListAsync(ct);
        if (stale.Count == 0) return;

        foreach (var subscription in stale) subscription.Status = "canceled";
        await db.SaveChangesAsync(ct);
        foreach (var userId in stale.Select(s => s.UserId).Distinct()) await wallet.SyncAsync(userId, ct);
    }
}
