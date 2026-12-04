using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Integrations.AppleWallet;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Passe do Apple Wallet que se atualiza sozinho (ADR 0037): marca a mudança e avisa os iPhones registrados,
/// que então baixam o passe novo pelo web service do PassKit. Chamado pelo <see cref="MemberWallet.SyncAsync"/>.
/// </summary>
public sealed class AppleWalletUpdates(
    AppDbContext db, IApplePushSender push, TimeProvider clock, ILogger<AppleWalletUpdates> log)
{
    /// <summary>Quanto o registro de uma conta excluída ainda espera o iPhone buscar o passe anulado.</summary>
    public static readonly TimeSpan ErasedRetention = TimeSpan.FromDays(30);

    /// <summary>O agora em segundos inteiros: o <c>Last-Modified</c> do HTTP não guarda fração.</summary>
    public static DateTimeOffset Now(TimeProvider clock) =>
        DateTimeOffset.FromUnixTimeSeconds(clock.GetUtcNow().ToUnixTimeSeconds());

    /// <summary>Nunca derruba quem chamou: o passe é um extra, então falha da Apple vira só log.</summary>
    public async Task SyncAsync(Guid userId, CancellationToken ct)
    {
        try
        {
            var registrations = db.AppleWalletRegistrations.Where(r => r.UserId == userId);
            if (await registrations.MaxAsync(r => (DateTimeOffset?)r.PassUpdatedAt, ct) is not { } last) return;

            // Sempre depois da marca anterior, mesmo com duas mudanças no mesmo segundo.
            var now = Now(clock);
            var stamp = now > last ? now : last.AddSeconds(1);
            await registrations.ExecuteUpdateAsync(s => s.SetProperty(r => r.PassUpdatedAt, stamp), ct);

            foreach (var token in await registrations.Select(r => r.PushToken).Distinct().ToListAsync(ct))
            {
                if (await push.SendAsync(token, ct) == ApplePushResult.TokenGone)
                    await registrations.Where(r => r.PushToken == token).ExecuteDeleteAsync(ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(ex, "Não foi possível avisar o Apple Wallet do sócio {UserId}", userId);
        }
    }
}
