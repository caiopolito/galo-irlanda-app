using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Kit de boas-vindas pago, entregue em mãos. Não depende da assinatura, para o kit poder ser vendido avulso
/// no futuro (ADR 0025). Nasce no webhook do Stripe; o admin só marca a entrega.
/// </summary>
public sealed class KitOrder : AuditableEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; init; }
    /// <summary>Checkout em que o kit foi pago: um pedido por checkout, mesmo com o Stripe reenviando o aviso.</summary>
    public required string StripeCheckoutSessionId { get; init; }
    public DateTimeOffset PurchasedAt { get; init; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public Guid? DeliveredBy { get; set; }
    public uint Version { get; private set; }
}

internal sealed class KitOrderConfiguration : IEntityTypeConfiguration<KitOrder>
{
    public void Configure(EntityTypeBuilder<KitOrder> b)
    {
        b.ConfigureAudit();
        b.Property(k => k.StripeCheckoutSessionId).HasMaxLength(100);
        b.HasIndex(k => k.StripeCheckoutSessionId).IsUnique();
        b.HasIndex(k => k.UserId);
        b.HasOne<User>().WithMany().HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(k => k.DeliveredBy).OnDelete(DeleteBehavior.SetNull);
        b.Property(k => k.Version).IsRowVersion();
    }
}
