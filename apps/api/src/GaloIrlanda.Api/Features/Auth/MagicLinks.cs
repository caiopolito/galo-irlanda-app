using System.Net;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Email;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Cria o link de acesso e manda por e-mail, no máximo 3 por endereço a cada 15 minutos.</summary>
public sealed class MagicLinks(AppDbContext db, IEmailSender email, IConfiguration configuration, TimeProvider clock)
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(15);
    public const int MaxPerWindow = 3;

    public async Task SendAsync(User user, string? returnTo, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var recent = await db.LoginTokens.CountAsync(
            t => t.UserId == user.Id && t.CreatedAt > now - TokenLifetime, ct);
        if (recent >= MaxPerWindow) return;

        var (token, hash) = LoginTokenCodec.Create();
        db.LoginTokens.Add(new LoginToken
        {
            UserId = user.Id,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + TokenLifetime,
        });
        await db.SaveChangesAsync(ct);

        var link = $"{configuration["Site:PublicUrl"]}/sign-in?token={token}{ReturnPath.Query(returnTo)}";
        await email.SendAsync(Message(user, link), ct);
    }

    private static EmailMessage Message(User user, string link)
    {
        var name = WebUtility.HtmlEncode(user.DisplayName);
        return new EmailMessage(
            To: user.Email,
            Subject: "Seu link de acesso ao Galo Irlanda",
            Html: $"""
                <p>Fala, {name}!</p>
                <p><a href="{link}">Clique aqui para entrar no Galo Irlanda</a>.</p>
                <p>O link vale por 15 minutos e só funciona uma vez. Se não foi você que pediu, é só ignorar.</p>
                """,
            Text: $"""
                Fala, {user.DisplayName}!

                Entre no Galo Irlanda por este link: {link}

                O link vale por 15 minutos e só funciona uma vez. Se não foi você que pediu, é só ignorar.
                """);
    }
}
