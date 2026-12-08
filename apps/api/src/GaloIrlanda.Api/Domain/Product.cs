using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>Pronta entrega tem estoque; lote é vendido sob encomenda e feito quando o lote fecha (ADR 0043).</summary>
public enum ProductKind { Stock, Batch }

public enum BatchStatus { Open, Closed, Canceled }

public sealed class Product : AuditableEntity, IPublicContent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public string? DescriptionEn { get; set; }
    public Guid? PhotoId { get; set; }
    public ProductKind Kind { get; init; }
    /// <summary>Desconto de quem está com a mensalidade em dia, em %.</summary>
    public short MemberDiscountPercent { get; set; }
    /// <summary>Peso de uma unidade, para o frete.</summary>
    public int WeightGrams { get; set; }
    public short SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public uint Version { get; private set; }
    public List<ProductVariant> Variants { get; } = [];

    bool IPublicContent.IsPublic => IsActive;
}

/// <summary>O que se compra de fato: um tamanho de camiseta, ou o produto inteiro quando não há variação.</summary>
public sealed class ProductVariant
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProductId { get; init; }
    public required string Label { get; set; }
    public string? LabelEn { get; set; }
    public int PriceCents { get; set; }
    /// <summary>Unidades à venda; só vale em pronta entrega.</summary>
    public int Stock { get; set; }
    public short SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Vender muda o estoque e a versão: o admin não grava por cima de um número velho.</summary>
    public uint Version { get; private set; }
}

/// <summary>Uma faixa do frete: pedido até <c>MaxGrams</c> paga <c>PriceCents</c>. Sem faixa, só retirada.</summary>
public sealed class ShippingRate
{
    public int MaxGrams { get; init; }
    public int PriceCents { get; set; }
}

/// <summary>Um lote de encomendas: o que não bate a meta é prorrogado uma vez; depois, cancelado e reembolsado.</summary>
public sealed class ProductBatch : AuditableEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProductId { get; init; }
    public int MinimumQuantity { get; init; }
    public DateTimeOffset ClosesAt { get; set; }
    public bool Extended { get; set; }
    public BatchStatus Status { get; set; }
    public uint Version { get; private set; }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ConfigureAudit();
        b.Property(p => p.Name).HasMaxLength(80);
        b.Property(p => p.NameEn).HasMaxLength(80);
        b.Property(p => p.Description).HasMaxLength(500);
        b.Property(p => p.DescriptionEn).HasMaxLength(500);
        b.Property(p => p.Kind).HasTextConversion().HasMaxLength(10);
        b.Property(p => p.Version).IsRowVersion();
        b.HasOne<Photo>().WithMany().HasForeignKey(p => p.PhotoId).OnDelete(DeleteBehavior.SetNull);
        b.HasMany(p => p.Variants).WithOne().HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_products_kind", EnumText<ProductKind>.CheckSql("kind"));
            t.HasCheckConstraint("ck_products_discount", "member_discount_percent BETWEEN 0 AND 90");
            t.HasCheckConstraint("ck_products_weight", "weight_grams > 0");
        });
    }
}

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> b)
    {
        b.Property(v => v.Id).ValueGeneratedNever();
        b.Property(v => v.Label).HasMaxLength(40);
        b.Property(v => v.LabelEn).HasMaxLength(40);
        b.Property(v => v.Version).IsRowVersion();
        b.ToTable(t => t.HasCheckConstraint("ck_product_variants_amounts", "price_cents > 0 AND stock >= 0"));
    }
}

internal sealed class ShippingRateConfiguration : IEntityTypeConfiguration<ShippingRate>
{
    public void Configure(EntityTypeBuilder<ShippingRate> b)
    {
        b.HasKey(r => r.MaxGrams);
        b.Property(r => r.MaxGrams).ValueGeneratedNever();
        b.ToTable(t => t.HasCheckConstraint("ck_shipping_rates_amounts", "max_grams > 0 AND price_cents >= 0"));
    }
}

internal sealed class ProductBatchConfiguration : IEntityTypeConfiguration<ProductBatch>
{
    public void Configure(EntityTypeBuilder<ProductBatch> b)
    {
        b.ConfigureAudit();
        b.Property(x => x.Status).HasTextConversion().HasMaxLength(10);
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        // Um lote aberto por produto.
        b.HasIndex(x => x.ProductId).IsUnique().HasFilter("status = 'open'").HasDatabaseName("ux_product_batches_open");
        b.ToTable(t => t.HasCheckConstraint("ck_product_batches_status", EnumText<BatchStatus>.CheckSql("status")));
    }
}
