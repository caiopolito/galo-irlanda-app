using System.Net;
using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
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
        IConfiguration configuration, HttpContext http, TimeProvider clock, ILogger<Program> log, CancellationToken ct)
    {
        switch (await turnstile.CheckAsync(request.TurnstileToken, AuthModule.ClientIp(http), ct))
        {
            case TurnstileResult.Rejected:
                return Invalid("turnstileToken", Texts.HumanCheckFailed);
            case TurnstileResult.Unavailable:
                return TypedResults.Problem(statusCode: 503, title: Texts.SignupUnavailable);
        }

        var cityCode = string.IsNullOrEmpty(request.CityCode) ? null : request.CityCode.ToUpperInvariant();
        if (cityCode is not null && !await db.Cities.AnyAsync(c => c.Code == cityCode && c.IsActive, ct))
            return Invalid("cityCode", Texts.CityNotFound);

        var response = TypedResults.Ok(new Response(Texts.SignupSent));
        var address = request.Email.Trim();
        if (await db.Users.FirstOrDefaultAsync(u => u.Email == address, ct) is { } existing)
        {
            // Falha de envio responde igual para quem já tem conta e para quem não tem.
            if (existing.Status == UserStatus.Active && !await links.SendAsync(existing, request.ReturnTo, ct))
                return EmailDown();
            return response;
        }

        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await EmailAllowance.LockAsync(db, address, ct);
        var sentToday = await db.SignupRequests
            .Where(r => r.Email == address && r.CreatedAt > now - EmailAllowance.Day)
            .Select(r => r.CreatedAt)
            .ToListAsync(ct);
        if (email.SpendsQuota && !EmailAllowance.Allows(sentToday, now)) return response;

        var (token, hash) = LoginTokenCodec.Create();
        var pending = new SignupRequest
        {
            Email = address,
            FullName = request.FullName.Trim(),
            Phone = PhoneRules.Normalize(request.Phone),
            CityCode = cityCode,
            Newsletter = request.Newsletter,
            Locale = Languages.Current,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
        };
        db.SignupRequests.Add(pending);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var page = Languages.Path(Languages.Current, "/sign-up/confirm");
        var link = $"{configuration["Site:PublicUrl"]}{page}?token={token}{ReturnPath.Query(request.ReturnTo)}";
        if (await email.TrySendAsync(Message(address, request.FullName.Trim(), link), log, "cadastro", ct))
            return response;

        await db.SignupRequests.Where(r => r.Id == pending.Id).ExecuteDeleteAsync(ct);
        return EmailDown();
    }

    private static ProblemHttpResult EmailDown() => TypedResults.Problem(statusCode: 503, title: Texts.EmailUnavailable);

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static EmailMessage Message(string address, string fullName, string link)
    {
        var greeting = Texts.EmailGreeting(User.FirstName(fullName));
        return new EmailMessage(
            To: address,
            Subject: Texts.SignupEmailSubject,
            Html: $"""
                <p>{WebUtility.HtmlEncode(greeting)}</p>
                <p><a href="{link}">{Texts.SignupEmailAction}</a>.</p>
                <p>{Texts.SignupEmailNote}</p>
                """,
            Text: $"""
                {greeting}

                {Texts.SignupEmailTextAction(link)}

                {Texts.SignupEmailNote}
                """);
    }
}
