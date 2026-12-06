using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Link "Adicionar à Apple Wallet" para o app: vale por poucos minutos e abre o passe no Safari, como o botão do
/// site (ADR 0037). O endereço do passe com o token fica em <see cref="DownloadAppleWalletPass"/>.
/// </summary>
public static class GetAppleWalletLink
{
    public sealed record Response(string Url);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/card/apple-wallet/link", Handle)
            .WithName(nameof(GetAppleWalletLink))
            .WithSummary("Link de uso curto para adicionar a carteirinha ao Apple Wallet")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<Ok<Response>, NotFound, ProblemHttpResult>> Handle(
        CurrentUser currentUser, AppDbContext db, AppleWalletPass pass, AppleWalletLinks links,
        IConfiguration configuration, CancellationToken ct)
    {
        if (!pass.IsEnabled)
            return TypedResults.Problem(statusCode: 503, title: Texts.AppleWalletNotReady);

        var userId = currentUser.Id!.Value;
        if (!await db.Members.AnyAsync(m => m.UserId == userId, ct)) return TypedResults.NotFound();

        // O Safari não manda o idioma do app: vai no endereço, para o passe sair no mesmo idioma.
        var url = $"{configuration["Auth:PublicApiUrl"]}/api/public/apple-wallet/{Uri.EscapeDataString(links.Create(userId))}"
            + $"?ui-culture={Languages.Current}";
        return TypedResults.Ok(new Response(url));
    }
}
