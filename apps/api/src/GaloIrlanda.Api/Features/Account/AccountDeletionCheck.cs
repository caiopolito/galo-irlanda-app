using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>O que impede ou merece aviso antes de excluir uma conta (ADR 0028).</summary>
internal sealed record AccountDeletionCheck(string? Blocker, bool LosesPaidTime, bool PendingKit)
{
    public static async Task<AccountDeletionCheck> ForAsync(
        AppDbContext db, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var open = await db.Subscriptions
            .Where(s => s.UserId == userId && Subscription.OpenStatuses.Contains(s.Status))
            .Select(s => new { s.CancelAtPeriodEnd, s.CurrentPeriodEnd })
            .ToListAsync(ct);

        string? blocker = null;
        if (open.Any(s => !s.CancelAtPeriodEnd))
            blocker = Texts.DeletionCancelSubscription;
        else if (await db.UserRoles.AnyAsync(r => r.UserId == userId && r.Role == Roles.Admin, ct)
            && !await db.UserRoles.AnyAsync(r => r.UserId != userId && r.Role == Roles.Admin
                && db.Users.Any(u => u.Id == r.UserId && u.Status == UserStatus.Active), ct))
            blocker = Texts.DeletionOnlyAdmin;
        else if (await db.Orders.AnyAsync(o => o.UserId == userId && o.Status == OrderStatus.Paid, ct))
            blocker = Texts.DeletionPendingOrder;

        return new AccountDeletionCheck(
            blocker,
            LosesPaidTime: open.Any(s => s.CancelAtPeriodEnd && s.CurrentPeriodEnd > now),
            PendingKit: await db.KitOrders.AnyAsync(k => k.UserId == userId && k.DeliveredAt == null, ct));
    }
}
