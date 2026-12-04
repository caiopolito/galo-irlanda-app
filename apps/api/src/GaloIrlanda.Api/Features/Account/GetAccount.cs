using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>Perfil de quem está logado, sócio ou não. <c>MemberNumber</c> e <c>PhotoTagOptIn</c> só para sócios.</summary>
public static class GetAccount
{
    public sealed record Response(
        string Email, string DisplayName, string? FullName, string? Phone, string? CityCode, bool Newsletter,
        int? MemberNumber, bool? PhotoTagOptIn, uint Version);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", Handle).WithName(nameof(GetAccount)).WithSummary("Perfil da conta");

    private static async Task<Ok<Response>> Handle(CurrentUser currentUser, AppDbContext db, CancellationToken ct)
    {
        var user = await db.Users.SingleAsync(u => u.Id == currentUser.Id, ct);
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);

        return TypedResults.Ok(new Response(user.Email, user.DisplayName, user.FullName, user.Phone,
            user.CityCode?.Trim(), user.NewsletterConsentedAt is not null, member?.MemberNumber, member?.PhotoTagOptIn,
            user.Version));
    }
}
