using System.Net;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Email;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Cria o link de acesso e manda por e-mail, dentro do limite por endereço (<see cref="EmailAllowance"/>).</summary>
public sealed class MagicLinks(
    AppDbContext db, IEmailSender email, IConfiguration configuration, TimeProvider clock, ILogger<MagicLinks> log)
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(15);

    /// <summary><c>false</c> só quando o envio falhou; pedido acima do limite não manda nada e devolve <c>true</c>.</summary>
    /// <param name="withCode">O pedido é do app: o e-mail leva também o código de 6 dígitos.</param>
    public async Task<bool> SendAsync(User user, string? returnTo, CancellationToken ct, bool withCode = false)
    {
        var now = clock.GetUtcNow();
        var (token, hash) = LoginTokenCodec.Create();
        var row = new LoginToken { UserId = user.Id, TokenHash = hash, CreatedAt = now, ExpiresAt = now + TokenLifetime };
        var code = withCode ? LoginTokenCodec.CreateCode() : null;
        if (code is not null) row.CodeHash = LoginTokenCodec.HashCode(row.Id, code);
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            await EmailAllowance.LockAsync(db, user.Email, ct);
            var sentToday = await db.LoginTokens
                .Where(t => t.UserId == user.Id && t.CreatedAt > now - EmailAllowance.Day)
                .Select(t => t.CreatedAt)
                .ToListAsync(ct);
            if (email.SpendsQuota && !EmailAllowance.Allows(sentToday, now)) return true;

            db.LoginTokens.Add(row);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        // No idioma de quem está pedindo: é a tela que a pessoa está lendo.
        var page = Languages.Path(Languages.Current, "/sign-in");
        var link = $"{configuration["Site:PublicUrl"]}{page}?token={token}{ReturnPath.Query(returnTo)}";
        if (await email.TrySendAsync(Message(user, link, code), log, "acesso", ct)) return true;

        // E-mail que não saiu não gasta o limite de quem pediu.
        await db.LoginTokens.Where(t => t.Id == row.Id).ExecuteDeleteAsync(ct);
        return false;
    }

    private static EmailMessage Message(User user, string link, string? code)
    {
        var greeting = Texts.EmailGreeting(user.DisplayName);
        var typed = code is null ? "" : Texts.MagicLinkEmailCode(code);
        return new EmailMessage(
            To: user.Email,
            Subject: Texts.MagicLinkEmailSubject,
            Html: $"""
                <p>{WebUtility.HtmlEncode(greeting)}</p>
                <p><a href="{link}">{Texts.MagicLinkEmailAction}</a>.</p>
                <p>{typed}</p>
                <p>{Texts.MagicLinkEmailNote}</p>
                """,
            Text: $"""
                {greeting}

                {Texts.MagicLinkEmailTextAction(link)}

                {typed}

                {Texts.MagicLinkEmailNote}
                """);
    }
}
