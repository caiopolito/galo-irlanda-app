using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Cadastro esperando a confirmação por e-mail (ADR 0026). Só vira <see cref="User"/> quando o link é aberto:
/// usuários nunca são apagados, então cadastro falso fica aqui e some em um dia.
/// </summary>
public sealed class SignupRequest
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Email { get; init; }
    public required string FullName { get; init; }
    public required string Phone { get; init; }
    public string? CityCode { get; init; }
    public bool Newsletter { get; init; }
    /// <summary>Idioma em que a pessoa se cadastrou; passa para a conta.</summary>
    public string? Locale { get; init; }
    public required byte[] TokenHash { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}

internal sealed class SignupRequestConfiguration : IEntityTypeConfiguration<SignupRequest>
{
    public void Configure(EntityTypeBuilder<SignupRequest> b)
    {
        b.Property(r => r.Email).HasColumnType("citext");
        b.Property(r => r.FullName).HasMaxLength(120);
        b.Property(r => r.Phone).HasMaxLength(30);
        b.Property(r => r.CityCode).HasColumnType("char(3)");
        b.Property(r => r.Locale).HasMaxLength(5);
        b.ToTable(t => t.HasCheckConstraint("ck_signup_requests_locale", "locale IN ('pt-BR', 'en')"));
        b.HasIndex(r => r.TokenHash).IsUnique();
        b.HasIndex(r => new { r.Email, r.CreatedAt });
        b.HasIndex(r => r.ExpiresAt);
    }
}
