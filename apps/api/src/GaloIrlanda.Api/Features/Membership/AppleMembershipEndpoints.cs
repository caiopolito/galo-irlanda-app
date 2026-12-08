using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Integrations.AppStore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Membership;

/// <summary>O que o app precisa para vender a assinatura: os produtos, a marca da conta e se pode comprar.</summary>
public static class GetAppleMembership
{
    /// <summary>
    /// <c>Blocker</c>: por que não assinar (já é sócio, pagamento pendente). <c>ManagedByApple</c>: há assinatura
    /// da Apple em aberto, que se muda ou cancela nos Ajustes do iPhone.
    /// </summary>
    public sealed record Response(
        IReadOnlyList<string> ProductIds, Guid AccountToken, string? Blocker, bool ManagedByApple);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/apple", Handle).WithName(nameof(GetAppleMembership)).WithSummary("Assinatura pelo app");

    private static async Task<Ok<Response>> Handle(
        CurrentUser currentUser, AppDbContext db, IOptions<AppStoreOptions> options, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var open = await db.Subscriptions
            .Where(s => s.UserId == userId && Subscription.OpenStatuses.Contains(s.Status))
            .Select(s => new { s.Status, s.Store })
            .ToListAsync(ct);
        var blocker = open.Any(s => Subscription.ActiveStatuses.Contains(s.Status)) ? Texts.AlreadyMember
            : open.Count > 0 ? Texts.PaymentPending
            : null;

        return TypedResults.Ok(new Response(
            [options.Value.MonthlyProductId, options.Value.YearlyProductId], userId, blocker,
            open.Any(s => s.Store == SubscriptionStore.Apple)));
    }
}

/// <summary>Depois de comprar (ou em "restaurar compras"), o app manda a transação assinada pela Apple.</summary>
public static class SyncApplePurchase
{
    public sealed record Request(string SignedTransaction);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.SignedTransaction).NotEmpty().MaximumLength(20_000);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/apple", Handle).WithName(nameof(SyncApplePurchase)).WithSummary("Registra uma compra da Apple")
            .WithValidation<Request>();

    private static async Task<Results<Ok<MembershipState>, ValidationProblem>> Handle(
        Request request, CurrentUser currentUser, AppDbContext db, AppStoreSignedData apple,
        IOptions<AppStoreOptions> options, AppleMemberships memberships, CancellationToken ct)
    {
        if (apple.Read<AppStoreTransaction>(request.SignedTransaction) is not { } transaction
            || !options.Value.Accepts(transaction))
            return Invalid(Texts.ApplePurchaseInvalid);

        var userId = currentUser.Id!.Value;
        var result = await memberships.ApplyAsync(transaction, null,
            DateTimeOffset.FromUnixTimeMilliseconds(transaction.SignedDate!.Value), userId, ct);

        return result switch
        {
            ApplePurchaseResult.NotYours => Invalid(Texts.ApplePurchaseNotYours),
            ApplePurchaseResult.Expired => Invalid(Texts.ApplePurchaseExpired),
            _ => TypedResults.Ok(await MemberStatus.StateAsync(db, userId, ct)),
        };
    }

    private static ValidationProblem Invalid(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["signedTransaction"] = [message] });
}

/// <summary>
/// App Store Server Notifications (V2): renovação, cancelamento, falha de cobrança e reembolso. A autenticidade
/// vem da assinatura da Apple. Erro nosso responde 5xx e a Apple tenta de novo.
/// </summary>
public static class AppStoreNotifications
{
    public const string Path = "/app-store/notifications";

    public sealed record Body(string? SignedPayload);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost(Path, Handle).WithName(nameof(AppStoreNotifications)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<Ok, BadRequest>> Handle(
        Body body, AppStoreSignedData apple, IOptions<AppStoreOptions> options, AppleMemberships memberships,
        ILogger<Program> log, CancellationToken ct)
    {
        if (apple.Read<AppStoreNotification>(body.SignedPayload) is not { } notification)
        {
            log.LogWarning("Aviso da App Store recusado: assinatura não confere");
            return TypedResults.BadRequest();
        }

        // Aviso de teste não traz transação; compra de outro app ou ambiente não é nossa.
        if (apple.Read<AppStoreTransaction>(notification.Data?.SignedTransactionInfo) is not { } transaction
            || !options.Value.Accepts(transaction))
            return TypedResults.Ok();

        var renewal = apple.Read<AppStoreRenewal>(notification.Data!.SignedRenewalInfo);
        await memberships.ApplyAsync(transaction, renewal, DateTimeOffset.FromUnixTimeMilliseconds(
            notification.SignedDate ?? transaction.SignedDate!.Value), null, ct);
        return TypedResults.Ok();
    }
}
