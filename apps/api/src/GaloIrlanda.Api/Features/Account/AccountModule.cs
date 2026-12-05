using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.Account;

public static class AccountModule
{
    public static IServiceCollection AddAccount(this IServiceCollection services) =>
        services.AddSingleton<NewsletterLinks>();

    public static void MapAccountEndpoints(this EndpointGroups groups)
    {
        GetAccount.Map(groups.Account);
        UpdateAccount.Map(groups.Account);
        SetAccountLocale.Map(groups.Account);
        GetAccountDeletion.Map(groups.Account);
        DeleteAccount.Map(groups.Account);
        GetWhatsappGroup.Map(groups.Account);
        ExportMyData.Map(groups.Account);

        Unsubscribe.Map(groups.Public.MapGroup("/newsletter").WithTags("Público"));
        ExportNewsletter.Map(groups.Admin.MapGroup("/newsletter").WithTags("Admin · Usuários")
            .RequireAuthorization(Policies.Admin));
    }
}
