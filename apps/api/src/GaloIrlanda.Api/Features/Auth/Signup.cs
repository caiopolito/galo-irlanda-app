using System.Net;
using FluentValidation;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Email;
using GaloIrlanda.Api.Integrations.Turnstile;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Cadastro sem pagamento (ADR 0026): guarda o pedido e manda o link de confirmação; a conta nasce em
/// <see cref="ConfirmSignup"/>. A resposta é sempre a mesma: quem já tem conta recebe um link de acesso.
/// </summary>
public static class Signup
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    public sealed record Request(
        string FullName, string Email, string Phone, string? CityCode, bool Newsletter, string? TurnstileToken,
        string? ReturnTo = null);

    public sealed record Response(string Message);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
            RuleFor(x => x.Phone).PhoneNumber();
            RuleFor(x => x.CityCode).Length(3).When(x => !string.IsNullOrEmpty(x.CityCode));
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/signup", Handle)
            .WithName(nameof(Signup))
            .WithSummary("Pede uma conta: manda o link de confirmação por e-mail")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem, ProblemHttpResult>> Handle(
        Request request, AppDbContext db, ITurnstileVerifier turnstile, MagicLinks links, IEmailSender email,
        IConfiguration configuration, HttpContext http, TimeProvider clock, CancellationToken ct)
    {
        switch (await turnstile.CheckAsync(request.TurnstileToken, AuthModule.ClientIp(http), ct))
        {
            case TurnstileResult.Rejected:
                return Invalid("turnstileToken", "Não deu para confirmar que você é gente. Tente de novo.");
            case TurnstileResult.Unavailable:
                return TypedResults.Problem(statusCode: 503, title: "O cadastro está indisponível agora. Tente mais tarde.");
        }

        var cityCode = string.IsNullOrEmpty(request.CityCode) ? null : request.CityCode.ToUpperInvariant();
        if (cityCode is not null && !await db.Cities.AnyAsync(c => c.Code == cityCode && c.IsActive, ct))
            return Invalid("cityCode", "Cidade não encontrada.");

        var response = TypedResults.Ok(new Response(
            "Mandamos um e-mail para confirmar. Abra o link para entrar; ele vale por um dia."));
        var address = request.Email.Trim();
        if (await db.Users.FirstOrDefaultAsync(u => u.Email == address, ct) is { } existing)
        {
            if (existing.Status == UserStatus.Active) await links.SendAsync(existing, request.ReturnTo, ct);
            return response;
        }

        var now = clock.GetUtcNow();
        if (await db.SignupRequests.CountAsync(r => r.Email == address && r.CreatedAt > now - Window, ct) >= MagicLinks.MaxPerWindow)
            return response;

        var (token, hash) = LoginTokenCodec.Create();
        db.SignupRequests.Add(new SignupRequest
        {
            Email = address,
            FullName = request.FullName.Trim(),
            Phone = PhoneRules.Normalize(request.Phone),
            CityCode = cityCode,
            Newsletter = request.Newsletter,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
        });
        await db.SaveChangesAsync(ct);

        var link = $"{configuration["Site:PublicUrl"]}/criar-conta/confirmar?token={token}{ReturnPath.Query(request.ReturnTo)}";
        await email.SendAsync(Message(address, request.FullName.Trim(), link), ct);
        return response;
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static EmailMessage Message(string address, string fullName, string link) => new(
        To: address,
        Subject: "Confirme sua conta no Galo Irlanda",
        Html: $"""
            <p>Fala, {WebUtility.HtmlEncode(User.FirstName(fullName))}!</p>
            <p><a href="{link}">Clique aqui para confirmar sua conta no Galo Irlanda</a>.</p>
            <p>O link vale por um dia e só funciona uma vez. Se não foi você que pediu, é só ignorar: nenhuma conta é criada.</p>
            """,
        Text: $"""
            Fala, {User.FirstName(fullName)}!

            Confirme sua conta no Galo Irlanda por este link: {link}

            O link vale por um dia e só funciona uma vez. Se não foi você que pediu, é só ignorar: nenhuma conta é criada.
            """);
}
