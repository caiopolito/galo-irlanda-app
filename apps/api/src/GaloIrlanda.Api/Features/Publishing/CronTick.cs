using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Features.Photos;
using GaloIrlanda.Api.Features.Shop;
using GaloIrlanda.Api.Integrations.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Publishing;

/// <summary>
/// Chamado de hora em hora por um Cron Trigger da Cloudflare (<c>apps/cron</c>, ADR 0038): publica posts agendados que venceram,
/// limpa dados expirados e dispara a regeração pendente.
/// </summary>
public static class CronTick
{
    public sealed record Response(int DuePosts, int ExpiredTokens, int OldSessions, int PurgedPhotos, bool Triggered);

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/cron/tick", Handle).WithName(nameof(CronTick));

    private static async Task<Ok<Response>> Handle(
        AppDbContext db, SiteRebuilder rebuilder, IObjectStorage storage, ShopOrders orders,
        AppleMemberships apple, TimeProvider clock, CancellationToken ct)
    {
        var now = clock.GetUtcNow();

        // Posts agendados que passaram do horário desde o último disparo.
        var lastTriggeredAt = await db.SiteRebuildRequests.MaxAsync(r => r.TriggeredAt, ct) ?? DateTimeOffset.MinValue;
        var duePosts = await db.Posts.CountAsync(p =>
            p.Status == PostStatus.Published && p.PublishedAt > lastTriggeredAt && p.PublishedAt <= now, ct);
        if (duePosts > 0)
        {
            db.SiteRebuildRequests.Add(new SiteRebuildRequest
            {
                RequestedAt = now,
                Reason = "scheduled_posts",
            });
            await db.SaveChangesAsync(ct);
        }

        var expiredTokens = await db.LoginTokens
            .Where(t => t.ExpiresAt < now.AddHours(-24))
            .ExecuteDeleteAsync(ct);

        // Cadastros que ninguém confirmou (ADR 0026).
        await db.SignupRequests.Where(r => r.ExpiresAt < now).ExecuteDeleteAsync(ct);

        // Retenção (docs/database/schema.md): sessões somem 7 dias após expirar ou serem revogadas.
        var sessionCutoff = now.AddDays(-7);
        var oldSessions = await db.Sessions
            .Where(s => s.ExpiresAt < sessionCutoff || s.RevokedAt < sessionCutoff)
            .ExecuteDeleteAsync(ct);

        // Conta excluída: o registro do Apple Wallet só fica o tempo de o iPhone buscar o passe anulado.
        var erasedCutoff = now - AppleWalletUpdates.ErasedRetention;
        await db.AppleWalletRegistrations
            .Where(r => r.PassUpdatedAt < erasedCutoff
                && db.Users.Any(u => u.Id == r.UserId && u.Status == UserStatus.Erased))
            .ExecuteDeleteAsync(ct);

        await orders.ExpireAbandonedAsync(ct);
        await apple.ExpireStaleAsync(ct);

        // Fotos excluídas: apaga os arquivos e só depois a linha.
        var deletedPhotos = await db.Photos.Where(p => p.DeletedAt != null).ToListAsync(ct);
        foreach (var photo in deletedPhotos)
        {
            await storage.DeleteAsync(PhotoProcessor.Keys(photo.Id), ct);
            db.Photos.Remove(photo);
        }
        await db.SaveChangesAsync(ct);

        var triggered = await rebuilder.TryTriggerAsync(force: false, ct);
        return TypedResults.Ok(new Response(duePosts, expiredTokens, oldSessions, deletedPhotos.Count, triggered));
    }
}
