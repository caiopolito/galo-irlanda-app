using System.Security.Claims;
using System.Text.Encodings.Web;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Sessão do app nativo (ADR 0035): um token opaco por aparelho, entregue uma vez e guardado no Keychain. É a
/// mesma linha da tabela <c>sessions</c> do cookie (só o SHA-256), então expira, é revogada e aparece igual.
/// </summary>
public static class NativeSession
{
    /// <summary>Valor de <c>client</c> com que o app pede token em vez de cookie.</summary>
    public const string Client = "native";

    private const string Prefix = "Bearer ";

    public static Task<string> StartAsync(
        SessionTicketStore sessions, HttpContext http, User user, CancellationToken ct) =>
        sessions.StoreAsync(
            new AuthenticationTicket(
                UserPrincipal.Create(user.Id, user.DisplayName, user.Roles.Select(r => r.Role)),
                new AuthenticationProperties { IsPersistent = true },
                CookieAuthenticationDefaults.AuthenticationScheme),
            http, ct);

    public static string? Token(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString();
        if (!header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var token = header[Prefix.Length..].Trim();
        return token.Length is > 0 and <= 100 ? token : null;
    }
}

/// <summary>Autentica o <c>Authorization: Bearer</c> do app pela mesma tabela de sessões do cookie.</summary>
public sealed class BearerSessionHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    SessionTicketStore sessions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (NativeSession.Token(Request) is not { } token || await sessions.RetrieveAsync(token) is not { } session)
            return AuthenticateResult.Fail("Sessão inválida ou expirada.");

        return AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(session.Principal), session.Properties, AuthSchemes.Bearer));
    }
}
