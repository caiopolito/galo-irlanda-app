using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>O passe para quem abriu o link de <see cref="GetAppleWalletLink"/>: anônimo, mas só com o token vigente.</summary>
public static class DownloadAppleWalletPass
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/apple-wallet/{token}", Handle)
            .WithName(nameof(DownloadAppleWalletPass))
            .WithSummary("Passe do Apple Wallet pelo link de uso curto do app")
            .Produces(StatusCodes.Status200OK, contentType: AppleWalletPass.ContentType)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<Results<FileContentHttpResult, NotFound, ProblemHttpResult>> Handle(
        string token, AppleWalletLinks links, AppDbContext db, AppleWalletPass pass, CancellationToken ct) =>
        links.Read(token) is { } userId ? await GetAppleWalletPass.Build(userId, db, pass, ct) : TypedResults.NotFound();
}
