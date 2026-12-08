using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Pagamento e estoque do pedido. Cada passagem é uma transação que só vale se o pedido ainda estiver no estado
/// esperado: o Stripe repetir o aviso, ou o cron chegar junto, não devolve estoque duas vezes.
/// </summary>
public sealed class ShopOrders(AppDbContext db, TimeProvider clock)
{
    public async Task MarkPaidAsync(Guid orderId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var paid = await MoveAsync(orderId, OrderStatus.Pending, OrderStatus.Paid, now, ct);
        // Aviso atrasado de um pedido já expirado: o dinheiro entrou, então reserva de novo.
        if (!paid && await MoveAsync(orderId, OrderStatus.Expired, OrderStatus.Paid, now, ct))
        {
            await AddStockAsync(orderId, -1, ct);
            paid = true;
        }
        if (paid)
        {
            await db.Orders.Where(o => o.Id == orderId)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.PaidAt, now), ct);
        }
        await transaction.CommitAsync(ct);
    }

    /// <summary>Checkout que ninguém pagou: o estoque volta.</summary>
    public async Task ExpireAsync(Guid orderId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await MoveAsync(orderId, OrderStatus.Pending, OrderStatus.Expired, clock.GetUtcNow(), ct))
            await AddStockAsync(orderId, 1, ct);
        await transaction.CommitAsync(ct);
    }

    /// <summary>Rede de segurança para o aviso de expiração que não chegou (o Stripe tenta por horas).</summary>
    public async Task ExpireAbandonedAsync(CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow().AddHours(-24);
        var abandoned = await db.Orders.Where(o => o.Status == OrderStatus.Pending && o.ExpiresAt < cutoff)
            .Select(o => o.Id).ToListAsync(ct);
        foreach (var id in abandoned) await ExpireAsync(id, ct);
    }

    private async Task<bool> MoveAsync(Guid orderId, OrderStatus from, OrderStatus to, DateTimeOffset now, CancellationToken ct) =>
        await db.Orders.Where(o => o.Id == orderId && o.Status == from)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, to).SetProperty(o => o.UpdatedAt, now), ct) == 1;

    private async Task AddStockAsync(Guid orderId, int sign, CancellationToken ct)
    {
        var items = await db.OrderItems.Where(i => i.OrderId == orderId && i.BatchId == null)
            .Select(i => new { i.VariantId, i.Quantity }).ToListAsync(ct);
        foreach (var item in items)
        {
            var change = sign * item.Quantity;
            await db.ProductVariants.Where(v => v.Id == item.VariantId)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.Stock, v => Math.Max(0, v.Stock + change)), ct);
        }
    }
}
