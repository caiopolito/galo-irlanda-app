using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>
/// Excluir a conta é anonimizar na hora (ADR 0028; usuários nunca são apagados). O número de sócio e os
/// pedidos de kit ficam, só com ids. Com <c>KeepForNewsletter</c>, nome e e-mail seguem em
/// <c>newsletter_subscribers</c>.
/// </summary>
public static class DeleteAccount
{
    private const string ErasedName = "Ex-sócio";

    public sealed record Request(string ConfirmEmail, bool KeepForNewsletter);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.ConfirmEmail).NotEmpty().MaximumLength(254);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/delete", Handle).WithName(nameof(DeleteAccount)).WithSummary("Exclui a própria conta")
            .WithValidation<Request>();

    private static async Task<Results<NoContent, ValidationProblem>> Handle(
        Request request, CurrentUser currentUser, AppDbContext db, MemberWallet wallet, AppleAccess apple,
        HttpContext http, TimeProvider clock, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var now = clock.GetUtcNow();
        var user = await db.Users.Include(u => u.Roles).SingleAsync(u => u.Id == userId, ct);

        if (!string.Equals(request.ConfirmEmail.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
            return Invalid("confirmEmail", Texts.ConfirmEmailMismatch);
        var check = await AccountDeletionCheck.ForAsync(db, userId, now, ct);
        if (check.Blocker is not null) return Invalid("account", check.Blocker);

        var appleTokens = await db.AppleTokens.AsNoTracking().Where(t => t.UserId == userId).ToListAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Manutenção em lote (pula o interceptor de propósito): apaga o rastro da pessoa.
        await db.Sessions.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        await db.LoginTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
        await db.ExternalLogins.Where(l => l.UserId == userId).ExecuteDeleteAsync(ct);
        await db.AppleTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
        // Os pedidos ficam para a contabilidade, sem o endereço.
        await db.Orders.Where(o => o.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.ShippingName, (string?)null)
                .SetProperty(o => o.AddressLine1, (string?)null).SetProperty(o => o.AddressLine2, (string?)null)
                .SetProperty(o => o.Town, (string?)null).SetProperty(o => o.County, (string?)null)
                .SetProperty(o => o.Eircode, (string?)null), ct);
        await db.EventRsvps.Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
        await db.PhotoTags.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
        await db.PollBallots.Where(b => b.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.UserId, (Guid?)null), ct);
        var entityId = userId.ToString();
        await db.AuditEntries.Where(a => a.EntityId == entityId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Changes, (string?)null), ct);

        var contact = await db.NewsletterSubscribers.FirstOrDefaultAsync(s => s.Email == user.Email, ct);
        if (request.KeepForNewsletter)
        {
            var name = user.FullName ?? user.DisplayName;
            if (contact is null)
                db.NewsletterSubscribers.Add(new NewsletterSubscriber { Email = user.Email, Name = name, ConsentedAt = now });
            else
                (contact.Name, contact.ConsentedAt) = (name, now);
        }
        else if (contact is not null)
        {
            db.NewsletterSubscribers.Remove(contact);
        }

        user.Email = $"erased+{userId:N}@invalid";
        user.DisplayName = ErasedName;
        user.FullName = null;
        user.Phone = null;
        user.CityCode = null;
        user.NewsletterConsentedAt = null;
        user.LastLoginAt = null;
        user.Locale = null;
        user.Status = UserStatus.Erased;
        user.ErasedAt = now;
        user.Roles.Clear();
        UserAudit.Add(db, userId, userId, "erase", now);

        if (await db.Members.FirstOrDefaultAsync(m => m.UserId == userId, ct) is { } member)
        {
            member.FullName = ErasedName;
            member.Phone = null;
            member.CityCode = null;
            member.PhotoTagOptIn = false;
            member.GoogleWalletSavedAt = null;
            member.CardKeyVersion++; // o QR antigo deixa de valer
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        // A conta já saiu: quem fechar a tela agora não interrompe a revogação.
        await apple.RevokeAsync(appleTokens, CancellationToken.None);
        await wallet.SyncAsync(userId, ct);
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
