using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Integrations.GoogleWallet;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Aviso do Google quando um sócio salva ou remove a carteirinha do Google Wallet (ADR 0019). Fora de /api:
/// o Google não manda o header anti-CSRF; a autenticidade vem da assinatura. Os avisos são "melhor esforço"
/// e podem repetir: salvar de novo mantém a data original, remover de novo não muda nada.
/// </summary>
public static class ReceiveGoogleWalletCallback
{
    public const string Path = "/google-wallet/callback";

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost(Path, Handle).WithName(nameof(ReceiveGoogleWalletCallback)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<Ok, BadRequest>> Handle(
        HttpRequest request, GoogleWalletCallbackVerifier verifier, MemberWallet wallet, AppDbContext db,
        TimeProvider clock, ILoggerFactory logs, CancellationToken ct)
    {
        var log = logs.CreateLogger(nameof(ReceiveGoogleWalletCallback));
        var body = await new StreamReader(request.Body).ReadToEndAsync(ct);
        if (await verifier.VerifyAsync(body, ct) is not { } callback)
        {
            log.LogWarning("Aviso do Google Wallet recusado: assinatura, validade ou classe não conferem.");
            return TypedResults.BadRequest();
        }

        if (!wallet.TryGetUserId(callback.ObjectId, out var userId)) return TypedResults.Ok();
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.Ok();

        member.GoogleWalletSavedAt = callback.EventType == "save" ? member.GoogleWalletSavedAt ?? clock.GetUtcNow() : null;
        await db.SaveChangesAsync(ct);

        log.LogInformation("Google Wallet: sócio {UserId} {EventType}", userId, callback.EventType);
        return TypedResults.Ok();
    }
}
