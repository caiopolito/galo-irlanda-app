using System.Security.Cryptography;
using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// O app entra com o código de 6 dígitos do e-mail de acesso, para quando o link não abre nele (ADR 0040).
/// Só o código mais recente vale, por <see cref="MaxAttempts"/> tentativas; com os limites de envio por
/// endereço, adivinhar não é um caminho.
/// </summary>
public static class ConsumeSignInCode
{
    public const int MaxAttempts = 5;

    public sealed record Request(string Email, string Code);

    public sealed record Response(
        string SessionToken, Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
            RuleFor(x => x.Code).Matches("^[0-9]{6}$").WithMessage(_ => Texts.SignInCodeInvalid);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/magic-link/code", Handle)
            .WithName(nameof(ConsumeSignInCode))
            .WithSummary("O app entra com o código do e-mail")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem>> Handle(
        Request request, AppDbContext db, SessionTicketStore sessions, HttpContext http, TimeProvider clock,
        CancellationToken ct)
    {
        // Mesma resposta para endereço desconhecido, código errado, vencido ou esgotado.
        var user = await db.Users.Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim() && u.Status == UserStatus.Active, ct);
        if (user is null) return Invalid();

        var now = clock.GetUtcNow();
        var latest = await db.LoginTokens.AsNoTracking()
            .Where(t => t.UserId == user.Id && t.CodeHash != null && t.ConsumedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (latest is null) return Invalid();

        var row = db.LoginTokens.Where(t => t.Id == latest.Id && t.ConsumedAt == null);
        // A tentativa é gasta antes de conferir, num UPDATE só: pedidos simultâneos não ganham palpites a mais.
        if (await row.Where(t => t.CodeAttempts < MaxAttempts)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.CodeAttempts, t => (short)(t.CodeAttempts + 1)), ct) == 0)
            return Invalid();
        if (!CryptographicOperations.FixedTimeEquals(LoginTokenCodec.HashCode(latest.Id, request.Code), latest.CodeHash))
            return Invalid();
        // Consome o pedido inteiro: o link do mesmo e-mail também deixa de valer.
        if (await row.ExecuteUpdateAsync(s => s.SetProperty(t => t.ConsumedAt, now), ct) == 0) return Invalid();

        user.LastLoginAt = now;
        user.Locale ??= Languages.Current;
        await db.SaveChangesAsync(ct);

        var token = await NativeSession.StartAsync(sessions, http, user, ct);
        return TypedResults.Ok(new Response(
            token, user.Id, user.Email, user.DisplayName, user.Roles.Select(r => r.Role).ToList()));
    }

    private static ValidationProblem Invalid() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["code"] = [Texts.SignInCodeInvalid] });
}
