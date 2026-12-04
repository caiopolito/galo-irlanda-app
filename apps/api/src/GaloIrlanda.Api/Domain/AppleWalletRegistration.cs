using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// iPhone que salvou a carteirinha no Apple Wallet e quer saber quando ela muda (ADR 0037). Os dois códigos vêm
/// do próprio Wallet; nada vai para o audit_log. Some quando a pessoa remove o passe.
/// </summary>
public sealed class AppleWalletRegistration
{
    /// <summary>Identificador do aparelho na biblioteca do Wallet (<c>deviceLibraryIdentifier</c>).</summary>
    public required string DeviceId { get; init; }
    public Guid UserId { get; init; }
    /// <summary>Endereço do aviso no APNs; o Wallet pode trocar.</summary>
    public required string PushToken { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    /// <summary>Última mudança do passe, em segundos inteiros (é a precisão do <c>Last-Modified</c>).</summary>
    public DateTimeOffset PassUpdatedAt { get; set; }
}

internal sealed class AppleWalletRegistrationConfiguration : IEntityTypeConfiguration<AppleWalletRegistration>
{
    public void Configure(EntityTypeBuilder<AppleWalletRegistration> b)
    {
        b.HasKey(r => new { r.DeviceId, r.UserId });
        b.Property(r => r.DeviceId).HasMaxLength(200);
        b.Property(r => r.PushToken).HasMaxLength(200);
        b.HasIndex(r => r.UserId);
        b.HasOne<Member>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
