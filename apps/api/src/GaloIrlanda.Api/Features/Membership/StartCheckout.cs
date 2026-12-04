using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Integrations.Stripe;
using GaloIrlanda.Api.Integrations.Turnstile;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Membership;

/// <summary>
/// "Seja sócio": valida os dados e devolve o endereço do checkout do Stripe. Quem está logado assina pela
/// própria conta; sem login, só com e-mail novo, porque quem digita pode não ser o dono (ADR 0026). A pessoa só vira sócia
/// quando o pagamento é confirmado, no webhook (<see cref="StripeWebhook"/>). Os dados viajam nos
/// metadados do checkout; nada é gravado antes de pagar.
/// </summary>
public static class StartCheckout
{
    /// <summary>
    /// <c>Plan</c> vazio é a mensal. Para quem está logado, <c>Email</c> é ignorado e os dados que a conta já tem
    /// valem no lugar dos enviados. <c>TurnstileToken</c> só é exigido sem login.
    /// </summary>
    public sealed record Request(
        string FullName, string Email, string CityCode, string? Phone, string? ReferralCode, MembershipPlan? Plan = null,
        bool Newsletter = false, string? TurnstileToken = null);

    public sealed record Response(string CheckoutUrl);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
            RuleFor(x => x.CityCode).NotEmpty().Length(3);
            RuleFor(x => x.ReferralCode).MaximumLength(12);
            RuleFor(x => x.Plan).IsInEnum();
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/checkout", Handle)
            .WithName(nameof(StartCheckout))
            .WithSummary("Começa a adesão: devolve o link de pagamento da tarifa escolhida")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem, ProblemHttpResult>> Handle(
        Request request, AppDbContext db, IStripeGateway stripe, PlanCatalog plans, IOptions<StripeOptions> options,
        ITurnstileVerifier turnstile, CurrentUser currentUser, HttpContext http, IConfiguration configuration,
        CancellationToken ct)
    {
        if (!options.Value.IsConfigured)
            return TypedResults.Problem(statusCode: 503, title: "O pagamento ainda não está configurado. Fale com a diretoria.");

        var account = currentUser.Id is { } id ? await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct) : null;
        if (account is null)
        {
            switch (await turnstile.CheckAsync(request.TurnstileToken, AuthModule.ClientIp(http), ct))
            {
                case TurnstileResult.Rejected:
                    return Invalid("turnstileToken", "Não deu para confirmar que você é gente. Tente de novo.");
                case TurnstileResult.Unavailable:
                    return TypedResults.Problem(statusCode: 503, title: "A adesão está indisponível agora. Tente mais tarde.");
            }
        }

        var email = account?.Email ?? request.Email.Trim();
        var fullName = account?.FullName ?? request.FullName.Trim();
        var phone = account?.Phone ?? request.Phone;
        // Telefone antigo da conta vale como está; o digitado precisa passar na conferência.
        if (account?.Phone is null)
        {
            if (!PhoneRules.IsValid(phone)) return Invalid("phone", PhoneRules.Message);
            phone = PhoneRules.Normalize(phone!);
        }
        var cityCode = (account?.CityCode?.Trim() ?? request.CityCode).ToUpperInvariant();
        if (!await db.Cities.AnyAsync(c => c.Code == cityCode && c.IsActive, ct))
            return Invalid("cityCode", "Cidade não encontrada.");

        if (account is null && await db.Users.AnyAsync(u => u.Email == email, ct))
            return TypedResults.Problem(statusCode: 409,
                title: "Já existe uma conta com este e-mail. Entre para assinar.");

        var userId = account?.Id;
        var current = await db.Subscriptions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new { s.Status, s.StripeCustomerId })
            .ToListAsync(ct);
        if (current.Any(s => Subscription.ActiveStatuses.Contains(s.Status)))
            return TypedResults.Problem(statusCode: 409, title: "Você já é sócio. A sua carteirinha está na área do sócio.");
        if (current.Any(s => Subscription.OpenStatuses.Contains(s.Status)))
            return TypedResults.Problem(statusCode: 409,
                title: "Sua assinatura está com pagamento pendente. Regularize na área do sócio.");

        if (await plans.GetAsync(ct) is not { } catalog)
            return TypedResults.Problem(statusCode: 503, title: "Não conseguimos consultar os preços agora. Tente de novo.");
        var plan = request.Plan ?? MembershipPlan.Monthly;
        if (catalog.Find(plan) is not { } price)
            return Invalid("plan", "Essa tarifa não está disponível agora.");

        var site = configuration["Site:PublicUrl"];
        var planText = EnumText<MembershipPlan>.ToText(plan);
        string[] priceIds = price.KitPriceId is { } kit ? [price.RecurringPriceId, kit] : [price.RecurringPriceId];
        var url = await stripe.CreateCheckoutUrlAsync(new CheckoutRequest(
            email,
            priceIds,
            SuccessUrl: $"{site}/seja-socio/obrigado",
            CancelUrl: $"{site}/seja-socio/dados?tarifa={planText}&cancelado=1",
            Metadata: new Dictionary<string, string>
            {
                [MembershipMetadata.FullName] = fullName,
                [MembershipMetadata.CityCode] = cityCode,
                [MembershipMetadata.Phone] = phone!,
                [MembershipMetadata.ReferralCode] = request.ReferralCode?.Trim().ToUpperInvariant() ?? "",
                [MembershipMetadata.Plan] = planText,
                [MembershipMetadata.Newsletter] = request.Newsletter ? "true" : "",
            },
            CustomerId: current.FirstOrDefault()?.StripeCustomerId), ct);

        return TypedResults.Ok(new Response(url));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>Chaves dos metadados do checkout, lidas de volta no webhook.</summary>
public static class MembershipMetadata
{
    public const string FullName = "full_name";
    public const string CityCode = "city_code";
    public const string Phone = "phone";
    public const string ReferralCode = "referral_code";
    public const string Plan = "plan";
    public const string Newsletter = "newsletter";
}
