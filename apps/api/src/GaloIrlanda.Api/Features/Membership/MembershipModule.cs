using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.Membership;

public static class MembershipModule
{
    public static IServiceCollection AddMembership(this IServiceCollection services) =>
        services.AddSingleton<PlanCatalog>().AddScoped<ProvisionMember>().AddScoped<AppleMemberships>();

    public static void MapMembershipEndpoints(this EndpointGroups groups, IEndpointRouteBuilder app)
    {
        var membership = groups.Public.MapGroup("/membership").WithTags("Público");
        ListMembershipPlans.Map(membership);
        StartCheckout.Map(membership);
        // Fora de /api: o Stripe não manda o header anti-CSRF; a autenticidade vem da assinatura.
        StripeWebhook.Map(app);
        AppStoreNotifications.Map(app);

        var account = groups.Account.MapGroup("/membership").WithTags("Conta");
        GetAppleMembership.Map(account);
        SyncApplePurchase.Map(account);
    }
}
