using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Conta ligada a um login do Google ou da Apple (ADR 0039). O que identifica a pessoa lá é o <c>sub</c>:
/// o e-mail pode mudar, ou ser o endereço escondido da Apple.
/// </summary>
public sealed class ExternalLogin
{
    public required string Provider { get; init; }
    public required string Subject { get; init; }
    public Guid UserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

internal sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> b)
    {
        b.HasKey(l => new { l.Provider, l.Subject });
        b.Property(l => l.Provider).HasMaxLength(10);
        b.Property(l => l.Subject).HasMaxLength(255);
        b.HasIndex(l => l.UserId);
        b.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t => t.HasCheckConstraint("ck_external_logins_provider", "provider IN ('google', 'apple')"));
    }
}
