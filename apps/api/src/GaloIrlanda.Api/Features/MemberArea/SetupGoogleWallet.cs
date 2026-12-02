using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Grava na classe do passe o endereço dos avisos de salvar/remover (ADR 0019). Rodar uma vez depois de
/// configurar <c>GoogleWallet__CallbackUrl</c> (ou ao trocá-lo): POST /internal/google-wallet/setup.
/// </summary>
public static class SetupGoogleWallet
{
    public sealed record Response(string ClassId, string? CallbackUrl);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/google-wallet/setup", Handle).WithName(nameof(SetupGoogleWallet));

    private static async Task<Results<Ok<Response>, ProblemHttpResult>> Handle(MemberWallet wallet, CancellationToken ct)
    {
        if (!wallet.IsEnabled)
            return TypedResults.Problem(statusCode: 503, title: "O Google Wallet não está configurado.");

        await wallet.EnsureClassAsync(ct);
        return TypedResults.Ok(new Response(wallet.ClassId, wallet.CallbackUrl));
    }
}
