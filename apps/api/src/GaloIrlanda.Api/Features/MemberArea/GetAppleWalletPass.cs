using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// "Adicionar à Apple Wallet": o site só abre este endereço no Safari do iPhone, que mostra o passe e o botão
/// "Adicionar". Sem nome de arquivo: com ele, o Safari baixaria em vez de abrir o passe.
/// </summary>
public static class GetAppleWalletPass
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/card/apple-wallet", Handle)
            .WithName(nameof(GetAppleWalletPass))
            .WithSummary("Carteirinha para o Apple Wallet (.pkpass)")
            .Produces(StatusCodes.Status200OK, contentType: AppleWalletPass.ContentType)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static Task<Results<FileContentHttpResult, NotFound, ProblemHttpResult>> Handle(
        CurrentUser currentUser, AppDbContext db, AppleWalletPass pass, CancellationToken ct) =>
        Build(currentUser.Id!.Value, db, pass, ct);

    /// <summary>O passe de quem é <paramref name="userId"/>; também serve o link de uso curto do app.</summary>
    internal static async Task<Results<FileContentHttpResult, NotFound, ProblemHttpResult>> Build(
        Guid userId, AppDbContext db, AppleWalletPass pass, CancellationToken ct)
    {
        if (!pass.IsEnabled)
            return TypedResults.Problem(statusCode: 503, title: Texts.AppleWalletNotReady);

        var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.NotFound();

        var state = await MemberStatus.StateAsync(db, userId, ct);
        var saved = await db.Users.Where(u => u.Id == userId).Select(u => u.Locale).SingleAsync(ct);
        return TypedResults.File(pass.Build(member, state, saved ?? Languages.Current), AppleWalletPass.ContentType);
    }
}
