using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>Pending: checkout aberto, estoque reservado. Expired: não pagou e o estoque voltou.</summary>
public enum OrderStatus { Pending, Paid, Fulfilled, Expired, Refunded }

public enum DeliveryMethod { Pickup, Post }

/// <summary>
/// Pedido da loja (ADR 0043). Não herda <see cref="AuditableEntity"/> de propósito: o endereço de entrega não
/// pode ir para o histórico de alterações.
/// </summary>
public sealed class Order : ITimestamped
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    /// <summary>Número que a pessoa e o admin leem.</summary>
    public int Number { get; private set; }
    public Guid UserId { get; init; }
    public OrderStatus Status { get; set; }
    public DeliveryMethod Delivery { get; init; }
    public string? ShippingName { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Town { get; set; }
    public string? County { get; set; }
    public string? Eircode { get; set; }
    public int ShippingCents { get; init; }
    public int TotalCents { get; init; }
    public string? StripeCheckoutSessionId { get; set; }
    /// <summary>Quando o checkout do Stripe deixa de aceitar o pagamento.</summary>
    public DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? FulfilledAt { get; set; }
    public Guid? FulfilledBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public uint Version { get; private set; }
    public List<OrderItem> Items { get; } = [];
}

/// <summary>Nome e preço copiados na compra: mudar o produto depois não muda o pedido.</summary>
public sealed class OrderItem
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid OrderId { get; init; }
    public Guid VariantId { get; init; }
    public Guid? BatchId { get; init; }
    public required string ProductName { get; init; }
    public required string VariantLabel { get; init; }
    public int Quantity { get; init; }
    public int UnitPriceCents { get; init; }
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.Property(o => o.Number).UseIdentityAlwaysColumn();
        b.HasIndex(o => o.Number).IsUnique();
        b.HasIndex(o => o.UserId);
        b.HasIndex(o => o.StripeCheckoutSessionId).IsUnique();
        b.Property(o => o.Status).HasTextConversion().HasMaxLength(10);
        b.Property(o => o.Delivery).HasTextConversion().HasMaxLength(10);
        b.Property(o => o.ShippingName).HasMaxLength(120);
        b.Property(o => o.AddressLine1).HasMaxLength(120);
        b.Property(o => o.AddressLine2).HasMaxLength(120);
        b.Property(o => o.Town).HasMaxLength(60);
        b.Property(o => o.County).HasMaxLength(30);
        b.Property(o => o.Eircode).HasMaxLength(8);
        b.Property(o => o.StripeCheckoutSessionId).HasMaxLength(100);
        b.Property(o => o.Version).IsRowVersion();
        b.HasOne<User>().WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(o => o.FulfilledBy).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_orders_status", EnumText<OrderStatus>.CheckSql("status"));
            t.HasCheckConstraint("ck_orders_delivery", EnumText<DeliveryMethod>.CheckSql("delivery"));
        });
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.ProductName).HasMaxLength(80);
        b.Property(i => i.VariantLabel).HasMaxLength(40);
        // Variante vendida não é apagada, só desativada.
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(i => i.VariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductBatch>().WithMany().HasForeignKey(i => i.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(i => i.BatchId);
        b.ToTable(t => t.HasCheckConstraint("ck_order_items_quantity", "quantity > 0"));
    }
}
