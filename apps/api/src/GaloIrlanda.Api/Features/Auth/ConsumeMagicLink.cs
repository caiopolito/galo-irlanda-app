using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Troca o token do link pelo cookie de sessão. É um POST chamado pela página /sign-in do front:
/// consumir em GET deixaria scanners de e-mail queimarem o link.
/// </summary>
public static class ConsumeMagicLink
{
    /// <summary><c>Client</c>: <c>native</c> (o app) recebe um token de sessão em vez do cookie (ADR 0035).</summary>
    public sealed record Request(string Token, string? Client = null);

    public sealed record Response(
        Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles, string? SessionToken = null);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Token).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Client).Must(c => c is null or NativeSession.Client).WithMessage(_ => Texts.RequestInvalid);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/magic-link/consume", Handle)
            .WithName(nameof(ConsumeMagicLink))
            .WithSummary("Entra com o token do link mágico")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem>> Handle(
        Request request, AppDbContext db, HttpContext http, SessionTicketStore sessions, TimeProvider clock,
        CancellationToken ct)
    {
        if (!LoginTokenCodec.TryHash(request.Token, out var hash)) return Invalid();

        var now = clock.GetUtcNow();
        var valid = db.LoginTokens.Where(t => t.TokenHash == hash && t.ConsumedAt == null && t.ExpiresAt > now);

        var userId = await valid.Select(t => (Guid?)t.UserId).FirstOrDefaultAsync(ct);
        // Consumo atômico: se duas abas usarem o mesmo link ao mesmo tempo, só uma entra.
        if (userId is null || await valid.ExecuteUpdateAsync(s => s.SetProperty(t => t.ConsumedAt, now), ct) == 0)
            return Invalid();

        var user = await db.Users.Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId && u.Status == UserStatus.Active, ct);
        if (user is null) return Invalid();

        user.LastLoginAt = now;
        // Conta de antes do site ter dois idiomas: fica com o de quem está entrando (ADR 0031).
        user.Locale ??= Languages.Current;
        await db.SaveChangesAsync(ct);

        var roles = user.Roles.Select(r => r.Role).ToList();
        if (request.Client == NativeSession.Client)
        {
            var token = await NativeSession.StartAsync(sessions, http, user, ct);
            return TypedResults.Ok(new Response(user.Id, user.Email, user.DisplayName, roles, token));
        }

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            UserPrincipal.Create(user.Id, user.DisplayName, roles),
            new AuthenticationProperties { IsPersistent = true });

        return TypedResults.Ok(new Response(user.Id, user.Email, user.DisplayName, roles));
    }

    private static ValidationProblem Invalid() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["token"] = [Texts.MagicLinkInvalid] });
}
