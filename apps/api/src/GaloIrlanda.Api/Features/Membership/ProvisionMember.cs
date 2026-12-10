using System.Security.Cryptography;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Integrations.Email;
using GaloIrlanda.Api.Integrations.Stripe;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Membership;

/// <summary>
/// "Pagou, virou sócio": cria (ou reaproveita) o usuário, a ficha de sócio com número da carteirinha,
/// o papel <c>member</c> e o espelho da assinatura. Idempotente: rodar de novo não duplica nada.
/// Para exigir aprovação no futuro, é aqui que a regra muda.
/// </summary>
public sealed class ProvisionMember(
    AppDbContext db, IEmailSender email, IConfiguration configuration, TimeProvider clock, ILogger<ProvisionMember> log)
{
    private const string ReferralAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public sealed record Input(
        string Email,
        string FullName,
        string CityCode,
        string? Phone,
        string? ReferralCode,
        string? StripeCustomerId,
        string? StripeSubscriptionId,
        SubscriptionState Subscription,
        DateTimeOffset EventAt,
        string? KitCheckoutSessionId = null,
        bool Newsletter = false,
        string? Locale = null,
        string? AppleOriginalTransactionId = null);

    public async Task<Member> RunAsync(Input input, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == input.Email, ct);
        if (user is null)
        {
            user = new User { Email = input.Email, DisplayName = User.FirstName(input.FullName) };
            db.Users.Add(user);
            await NewsletterContacts.AbsorbAsync(db, user, ct);
        }

        var cityCode = await db.Cities.AnyAsync(c => c.Code == input.CityCode, ct) ? input.CityCode : "DUB";
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
        var isNewMember = member is null;
        if (member is null)
        {
            var referrer = string.IsNullOrEmpty(input.ReferralCode)
                ? null
                : await db.Members.Where(m => m.ReferralCode == input.ReferralCode).Select(m => (Guid?)m.UserId).FirstOrDefaultAsync(ct);
            member = new Member
            {
                UserId = user.Id,
                FullName = input.FullName,
                Phone = string.IsNullOrEmpty(input.Phone) ? null : input.Phone,
                CityCode = cityCode,
                JoinedAt = now,
                ReferralCode = NewReferralCode(),
                ReferredBy = referrer,
            };
            db.Members.Add(member);
        }

        // Dados que a conta já tem não são sobrescritos (ADR 0026).
        user.FullName ??= input.FullName;
        user.Phone ??= string.IsNullOrEmpty(input.Phone) ? null : input.Phone;
        user.CityCode ??= cityCode;
        user.Locale ??= input.Locale;
        if (input.Newsletter) user.NewsletterConsentedAt ??= now;

        if (user.Roles.All(r => r.Role != Roles.Member))
            user.Roles.Add(new UserRole { UserId = user.Id, Role = Roles.Member, GrantedAt = now });
        if (user.Status == UserStatus.Disabled) user.Status = UserStatus.Active;

        var known = input.AppleOriginalTransactionId is { } apple
            ? await db.Subscriptions.AnyAsync(s => s.AppleOriginalTransactionId == apple, ct)
            : await db.Subscriptions.AnyAsync(s => s.StripeSubscriptionId == input.StripeSubscriptionId, ct);
        if (!known)
        {
            db.Subscriptions.Add(new Subscription
            {
                UserId = user.Id,
                Store = input.AppleOriginalTransactionId is null ? SubscriptionStore.Stripe : SubscriptionStore.Apple,
                AppleOriginalTransactionId = input.AppleOriginalTransactionId,
                StripeCustomerId = input.StripeCustomerId,
                StripeSubscriptionId = input.StripeSubscriptionId,
                Status = input.Subscription.Status,
                CurrentPeriodEnd = input.Subscription.CurrentPeriodEnd,
                CancelAtPeriodEnd = input.Subscription.CancelAtPeriodEnd,
                BillingInterval = input.Subscription.Interval ?? BillingInterval.Month,
                LastEventAt = input.EventAt,
            });
        }

        if (input.KitCheckoutSessionId is { } checkout
            && !await db.KitOrders.AnyAsync(k => k.StripeCheckoutSessionId == checkout, ct))
        {
            db.KitOrders.Add(new KitOrder { UserId = user.Id, StripeCheckoutSessionId = checkout, PurchasedAt = now });
        }

        await db.SaveChangesAsync(ct);

        if (isNewMember) await SendWelcomeAsync(user, member, ct);
        return member;
    }

    /// <summary>A adesão já está gravada: boas-vindas que não saem não podem derrubar o aviso de pagamento.</summary>
    private Task SendWelcomeAsync(User user, Member member, CancellationToken ct) =>
        email.TrySendAsync(Welcome(user, member.MemberNumber.ToString("0000")), log, "boas-vindas", ct);

    /// <summary>No idioma da pessoa: quem chama é o aviso de pagamento, que não tem um.</summary>
    private EmailMessage Welcome(User user, string number)
    {
        using var language = Languages.Use(user.Locale);
        var link = $"{configuration["Site:PublicUrl"]}{Languages.Path(user.Locale, "/sign-in")}";
        var greeting = Texts.EmailGreeting(user.DisplayName);
        return new EmailMessage(
            To: user.Email,
            Subject: Texts.WelcomeEmailSubject(number),
            Html: $"""
                <p>{System.Net.WebUtility.HtmlEncode(greeting)}</p>
                <p>{Texts.WelcomeEmailConfirmed(number)}</p>
                <p>{Texts.WelcomeEmailCard($"<a href=\"{link}\">{link}</a>")}</p>
                """,
            Text: $"""
                {greeting}

                {Texts.WelcomeEmailConfirmed(number)}
                {Texts.WelcomeEmailCard(link)}
                """);
    }

    private static string NewReferralCode() =>
        string.Concat(Enumerable.Range(0, 8).Select(_ => ReferralAlphabet[RandomNumberGenerator.GetInt32(ReferralAlphabet.Length)]));
}
