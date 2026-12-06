using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.MemberArea;

public static class MemberAreaModule
{
    public static IServiceCollection AddMemberArea(this IServiceCollection services) =>
        services.AddSingleton<MemberCard>().AddScoped<MemberWallet>()
            .AddSingleton<AppleWalletPass>().AddSingleton<AppleWalletLinks>().AddScoped<AppleWalletUpdates>();

    public static void MapMemberAreaEndpoints(this EndpointGroups groups, IEndpointRouteBuilder app)
    {
        GetMemberDashboard.Map(groups.Member);
        UpdateMemberProfile.Map(groups.Member);
        GetMemberCard.Map(groups.Member);
        GetGoogleWalletLink.Map(groups.Member);
        GetAppleWalletPass.Map(groups.Member);
        GetAppleWalletLink.Map(groups.Member);
        ListMemberEvents.Map(groups.Member);
        SetRsvp.Map(groups.Member);
        GetBilling.Map(groups.Member);
        ListMemberPolls.Map(groups.Member);
        VotePoll.Map(groups.Member);
        ListMemberBenefits.Map(groups.Member);
        MyPhotos.Map(groups.Member);
        MemberDocuments.Map(groups.Member);

        VerifyMemberCard.Map(groups.Public.WithTags("Público"));
        DownloadAppleWalletPass.Map(groups.Public.WithTags("Público"));

        // Google Wallet: avisos de salvar/remover (assinados pelo Google) e o registro do endereço na classe.
        ReceiveGoogleWalletCallback.Map(app);
        SetupGoogleWallet.Map(groups.Internal);

        // Apple Wallet: o web service do PassKit, que o iPhone chama (ADR 0037).
        RegisterApplePassDevice.Map(app);
        UnregisterApplePassDevice.Map(app);
        ListUpdatedApplePasses.Map(app);
        GetUpdatedApplePass.Map(app);
        ReceiveApplePassLog.Map(app);
    }
}
