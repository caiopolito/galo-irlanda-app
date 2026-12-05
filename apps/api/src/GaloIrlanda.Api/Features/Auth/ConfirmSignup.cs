using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>O link do cadastro foi aberto: cria a conta (sem papel nenhum) e já entra. Por POST, como o link mágico.</summary>
public static class ConfirmSignup
{
    /// <summary><c>Client</c>: <c>native</c> (o app) recebe um token de sessão em vez do cookie (ADR 0035).</summary>
    public sealed record Request(string Token, string? Client = null);

    public sealed record Response(string SessionToken);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Token).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Client).Must(c => c is null or NativeSession.Client).WithMessage(_ => Texts.RequestInvalid);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/signup/confirm", Handle)
            .WithName(nameof(ConfirmSignup))
            .WithSummary("Confirma o cadastro e entra")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<NoContent, Ok<Response>, ValidationProblem>> Handle(
        Request request, AppDbContext db, HttpContext http, SessionTicketStore sessions, TimeProvider clock,
        CancellationToken ct)
    {
        if (!LoginTokenCodec.TryHash(request.Token, out var hash)) return Invalid();

        var now = clock.GetUtcNow();
        var valid = db.SignupRequests.Where(r => r.TokenHash == hash && r.ExpiresAt > now);
        var pending = await valid.AsNoTracking().FirstOrDefaultAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Consumo atômico: duas abas com o mesmo link criam uma conta só.
        if (pending is null || await valid.ExecuteDeleteAsync(ct) == 0) return Invalid();

        // A conta pode ter surgido nesse meio-tempo (pagamento, convite). Quem abriu o link é dono do e-mail.
        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == pending.Email, ct);
        if (user is { Status: not UserStatus.Active }) return Invalid();
        if (user is null)
        {
            user = new User
            {
                Email = pending.Email,
                DisplayName = User.FirstName(pending.FullName),
                FullName = pending.FullName,
                Phone = pending.Phone,
                CityCode = pending.CityCode,
                NewsletterConsentedAt = pending.Newsletter ? pending.CreatedAt : null,
            };
            db.Users.Add(user);
            await NewsletterContacts.AbsorbAsync(db, user, ct);
        }
        user.LastLoginAt = now;
        user.Locale ??= pending.Locale ?? Languages.Current;
        await db.SignupRequests.Where(r => r.Email == pending.Email).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        if (request.Client == NativeSession.Client)
            return TypedResults.Ok(new Response(await NativeSession.StartAsync(sessions, http, user, ct)));

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            UserPrincipal.Create(user.Id, user.DisplayName, user.Roles.Select(r => r.Role)),
            new AuthenticationProperties { IsPersistent = true });
        return TypedResults.NoContent();
    }

    private static ValidationProblem Invalid() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["token"] = [Texts.SignupLinkInvalid] });
}
