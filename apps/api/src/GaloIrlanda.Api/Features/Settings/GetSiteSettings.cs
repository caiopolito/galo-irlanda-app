using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Settings;

/// <summary>Configurações gerais do site (linha única): foto da home, mensalidade e links.</summary>
public static class GetSiteSettings
{
    public sealed record Response(
        Guid? HeroPhotoId, int? MembershipFeeCents, string MembershipCurrency, string? WhatsappUrl,
        string? InstagramUrl, string? ContactEmail, string? KitContents, string? KitDeliveryInfo, DateTimeOffset UpdatedAt,
        uint Version, string? KitContentsEn, string? KitDeliveryInfoEn);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", Handle).WithName(nameof(GetSiteSettings)).WithSummary("Configurações do site");

    private static async Task<Ok<Response>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(await db.SiteSettings
            .Select(s => new Response(s.HeroPhotoId, s.MembershipFeeCents, s.MembershipCurrency, s.WhatsappUrl,
                s.InstagramUrl, s.ContactEmail, s.KitContents, s.KitDeliveryInfo, s.UpdatedAt, s.Version,
                s.KitContentsEn, s.KitDeliveryInfoEn))
            .SingleAsync(ct));
}
