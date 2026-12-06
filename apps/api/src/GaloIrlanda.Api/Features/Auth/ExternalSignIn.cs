using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>O que o Google ou a Apple afirmam sobre quem entrou.</summary>
/// <param name="OwnsEmail">O provedor é quem manda nesse endereço: dá para entregar a conta que já usa o e-mail.</param>
public sealed record ExternalIdentity(
    string Provider, string Subject, string? Email, bool EmailVerified, bool OwnsEmail, string? FullName)
{
    /// <summary>Lê as claims do <c>id_token</c>, venha ele do site ou do app.</summary>
    /// <param name="fullName">O nome entregue fora do token (Apple); sem ele, vale a claim <c>name</c>.</param>
    public static ExternalIdentity From(string provider, string subject, Func<string, string?> claim, string? fullName)
    {
        var email = claim("email");
        var verified = string.Equals(claim("email_verified"), "true", StringComparison.OrdinalIgnoreCase);
        // O Google só é dono do endereço no Gmail e nos domínios do Workspace (claim "hd"). A Apple verifica o que manda.
        var ownsEmail = provider == ExternalProviders.Apple
            || claim("hd") is not null
            || email?.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) == true;
        return new ExternalIdentity(
            provider, subject, email, verified, ownsEmail,
            string.IsNullOrWhiteSpace(fullName) ? claim("name") : fullName);
    }
}

public enum ExternalSignInError
{
    /// <summary>O provedor não mandou um e-mail verificado.</summary>
    Email,
    /// <summary>Já existe conta com o e-mail, mas o provedor não é dono dele: entrar pelo link de acesso.</summary>
    Link,
    /// <summary>Conta desativada.</summary>
    Account,
}

public sealed record ExternalSignInResult(User? User, bool Created, ExternalSignInError? Error)
{
    public static ExternalSignInResult Failed(ExternalSignInError error) => new(null, false, error);
}

/// <summary>
/// De um login do Google ou da Apple para uma conta (ADR 0039): pela ligação já guardada; senão, pela conta
/// com o mesmo e-mail verificado; senão, cria a conta na hora, sem telefone.
/// </summary>
public sealed class ExternalSignIn(AppDbContext db, TimeProvider clock)
{
    public async Task<ExternalSignInResult> RunAsync(ExternalIdentity identity, string locale, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var created = false;
        var linked = await db.ExternalLogins
            .Where(l => l.Provider == identity.Provider && l.Subject == identity.Subject)
            .Select(l => (Guid?)l.UserId)
            .FirstOrDefaultAsync(ct);

        User? user;
        if (linked is { } userId)
        {
            user = await db.Users.Include(u => u.Roles).SingleAsync(u => u.Id == userId, ct);
        }
        else
        {
            if (identity.Email is not { Length: > 0 and <= 254 } email || !identity.EmailVerified)
                return ExternalSignInResult.Failed(ExternalSignInError.Email);

            user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == email, ct);
            if (user is not null && !identity.OwnsEmail) return ExternalSignInResult.Failed(ExternalSignInError.Link);
            if (user is null)
            {
                var name = Trimmed(identity.FullName);
                user = new User
                {
                    Email = email,
                    DisplayName = User.FirstName(name ?? email.Split('@')[0]),
                    FullName = name,
                };
                db.Users.Add(user);
                await NewsletterContacts.AbsorbAsync(db, user, ct);
                created = true;
            }
        }

        if (user.Status != UserStatus.Active) return ExternalSignInResult.Failed(ExternalSignInError.Account);

        if (linked is null)
        {
            db.ExternalLogins.Add(new ExternalLogin
            {
                Provider = identity.Provider, Subject = identity.Subject, UserId = user.Id, CreatedAt = now,
            });
        }
        user.LastLoginAt = now;
        user.Locale ??= Languages.Of(locale);
        await db.SaveChangesAsync(ct);
        return new ExternalSignInResult(user, created, null);
    }

    private static string? Trimmed(string? name)
    {
        var value = name?.Trim();
        if (string.IsNullOrEmpty(value)) return null;
        return value.Length <= 120 ? value : value[..120];
    }
}
