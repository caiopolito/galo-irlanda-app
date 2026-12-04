using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>Link "Adicionar ao Google Wallet": JWT assinado com o passe da carteirinha. O front só redireciona.</summary>
public static class GetGoogleWalletLink
{
    public sealed record Response(string Url);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/card/google-wallet", Handle)
            .WithName(nameof(GetGoogleWalletLink))
            .WithSummary("Link para adicionar a carteirinha ao Google Wallet")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<Response>, NotFound, ProblemHttpResult>> Handle(
        CurrentUser currentUser, AppDbContext db, MemberWallet wallet, CancellationToken ct)
    {
        if (!wallet.IsEnabled)
            return TypedResults.Problem(statusCode: 503, title: Texts.WalletNotReady);

        var userId = currentUser.Id!.Value;
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.NotFound();

        var state = await MemberStatus.StateAsync(db, userId, ct);
        var saved = await db.Users.Where(u => u.Id == userId).Select(u => u.Locale).SingleAsync(ct);
        return TypedResults.Ok(new Response(wallet.SaveUrl(member, state, saved ?? Languages.Current)));
    }
}
