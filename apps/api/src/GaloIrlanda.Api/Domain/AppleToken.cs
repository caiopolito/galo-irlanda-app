using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Refresh token do <i>Sign in with Apple</i>, guardado só para revogar o acesso quando a conta é excluída
/// (ADR 0041). Um por cliente: o site e o app recebem tokens separados.
/// </summary>
public sealed class AppleToken
{
    public Guid UserId { get; init; }
    public required string ClientId { get; init; }
    /// <summary>Cifrado com o Data Protection.</summary>
    public required string RefreshToken { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class AppleTokenConfiguration : IEntityTypeConfiguration<AppleToken>
{
    public void Configure(EntityTypeBuilder<AppleToken> b)
    {
        b.HasKey(t => new { t.UserId, t.ClientId });
        b.Property(t => t.ClientId).HasMaxLength(155);
        b.HasOne<User>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
