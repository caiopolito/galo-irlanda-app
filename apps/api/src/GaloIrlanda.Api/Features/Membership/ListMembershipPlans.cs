using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Membership;

/// <summary>
/// Tarifas da tela "Seja sócio". Com o Stripe configurado, só as que dá para comprar; sem ele, as quatro sem
/// valor (a tela mostra "€[valor]") e <c>CheckoutAvailable</c> falso.
/// </summary>
public static class ListMembershipPlans
{
    public sealed record Item(
        MembershipPlan Plan, BillingInterval Interval, bool IncludesKit, long? RecurringCents, long? KitCents);

    public sealed record Response(
        string Currency, bool CheckoutAvailable, IReadOnlyList<Item> Plans, string? KitContents, string? KitDeliveryInfo);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/plans", Handle).WithName(nameof(ListMembershipPlans)).WithSummary("Tarifas de sócio e preços")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(
        AppDbContext db, PlanCatalog plans, CancellationToken ct)
    {
        if (await plans.GetAsync(ct) is not { } catalog)
            return TypedResults.Problem(statusCode: 503, title: Texts.PricesUnavailable);

        var available = catalog.Plans.Count > 0;
        var items = available
            ? catalog.Plans.Select(p => Describe(p.Plan, p.RecurringCents, p.KitCents)).ToList()
            : Enum.GetValues<MembershipPlan>().Select(p => Describe(p, null, null)).ToList();
        var english = Languages.Current == Languages.English;
        var kit = await db.SiteSettings
            .Select(s => new
            {
                Contents = english ? s.KitContentsEn ?? s.KitContents : s.KitContents,
                DeliveryInfo = english ? s.KitDeliveryInfoEn ?? s.KitDeliveryInfo : s.KitDeliveryInfo,
            })
            .FirstOrDefaultAsync(ct);

        return TypedResults.Ok(new Response(catalog.Currency, available, items, kit?.Contents, kit?.DeliveryInfo));
    }

    private static Item Describe(MembershipPlan plan, long? recurringCents, long? kitCents) =>
        new(plan, plan.Interval(), plan.IncludesKit(), recurringCents, kitCents);
}
