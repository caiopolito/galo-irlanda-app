using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

public enum BillingInterval { Month, Year }

/// <summary>Quem cobra: o Stripe (site) ou a Apple (compra dentro do app, ADR 0044).</summary>
public enum SubscriptionStore { Stripe, Apple }

/// <summary>
/// Assinatura da mensalidade. A fonte da verdade é quem cobra (Stripe, ADR 0008, ou Apple, ADR 0044); aqui fica
/// só o espelho, com a mesma situação para os dois.
/// </summary>
public sealed class Subscription : ITimestamped
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid UserId { get; init; }
    public SubscriptionStore Store { get; init; }
    /// <summary>Preenchidos só no Stripe.</summary>
    public string? StripeCustomerId { get; init; }
    public string? StripeSubscriptionId { get; init; }
    /// <summary>Preenchido só na Apple: o mesmo em todas as renovações.</summary>
    public string? AppleOriginalTransactionId { get; init; }
    /// <summary>Status do Stripe: active, trialing, past_due, unpaid, canceled, incomplete, incomplete_expired, paused.</summary>
    public required string Status { get; set; }
    public DateTimeOffset? CurrentPeriodEnd { get; set; }
    /// <summary>Cobrança mensal ou anual, lida do preço da assinatura no Stripe.</summary>
    public BillingInterval BillingInterval { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    /// <summary>Data do evento do Stripe (ou da assinatura da Apple) que gerou o estado atual: eventos fora de ordem não sobrescrevem um mais novo.</summary>
    public DateTimeOffset LastEventAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public static readonly string[] ActiveStatuses = ["active", "trialing"];

    /// <summary>Assinaturas que ainda existem: quem tem uma não abre outra, regulariza onde paga.</summary>
    public static readonly string[] OpenStatuses = ["active", "trialing", "past_due", "unpaid", "paused"];

    public bool IsActive => ActiveStatuses.Contains(Status);
}

internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> b)
    {
        b.HasIndex(s => s.StripeSubscriptionId).IsUnique();
        b.HasIndex(s => s.UserId);
        b.HasIndex(s => s.StripeCustomerId);
        b.HasIndex(s => s.AppleOriginalTransactionId).IsUnique();
        // O padrão no banco cobre a versão anterior da API durante o deploy.
        b.Property(s => s.Store).HasTextConversion().HasMaxLength(10)
            .HasDefaultValue(SubscriptionStore.Stripe).HasSentinel(SubscriptionStore.Stripe);
        b.Property(s => s.AppleOriginalTransactionId).HasMaxLength(40);
        b.Property(s => s.Status).HasMaxLength(30);
        b.Property(s => s.BillingInterval).HasTextConversion().HasMaxLength(10);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_subscriptions_billing_interval", EnumText<BillingInterval>.CheckSql("billing_interval"));
            t.HasCheckConstraint("ck_subscriptions_store", EnumText<SubscriptionStore>.CheckSql("store"));
            t.HasCheckConstraint("ck_subscriptions_store_ids",
                "(store = 'stripe' AND stripe_customer_id IS NOT NULL AND stripe_subscription_id IS NOT NULL) " +
                "OR (store = 'apple' AND apple_original_transaction_id IS NOT NULL)");
        });
        b.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
