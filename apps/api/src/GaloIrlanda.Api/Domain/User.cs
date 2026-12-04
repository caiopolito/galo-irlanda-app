using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

public sealed class User : ITimestamped
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    /// <summary>Perfil de qualquer conta, sócia ou não (ADR 0026). Contas antigas podem não ter.</summary>
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? CityCode { get; set; }
    /// <summary>Quando aceitou receber novidades por e-mail; <c>null</c> = não aceitou (ADR 0028).</summary>
    public DateTimeOffset? NewsletterConsentedAt { get; set; }
    /// <summary>Idioma dos e-mails, do Stripe e da carteirinha (ADR 0031); <c>null</c> = português.</summary>
    public string? Locale { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTimeOffset? ErasedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<UserRole> Roles { get; } = [];
    public uint Version { get; private set; }

    /// <summary>Como chamar alguém de quem só se sabe o nome completo.</summary>
    public static string FirstName(string fullName)
    {
        var first = fullName.Trim().Split(' ', 2)[0];
        return first.Length <= 80 ? first : first[..80];
    }
}

public enum UserStatus { Active, Disabled, Erased }

public sealed class UserRole
{
    public Guid UserId { get; init; }
    public required string Role { get; init; }
    public DateTimeOffset GrantedAt { get; init; }
    public Guid? GrantedBy { get; init; }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(u => u.Email).HasColumnType("citext");
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.DisplayName).HasMaxLength(80);
        b.Property(u => u.FullName).HasMaxLength(120);
        b.Property(u => u.Phone).HasMaxLength(30);
        b.Property(u => u.CityCode).HasColumnType("char(3)");
        b.Property(u => u.Locale).HasMaxLength(5);
        b.HasOne<City>().WithMany().HasForeignKey(u => u.CityCode).OnDelete(DeleteBehavior.Restrict);
        b.Property(u => u.Status).HasTextConversion();
        b.Property(u => u.Version).IsRowVersion();
        b.HasMany(u => u.Roles).WithOne().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_users_status", EnumText<UserStatus>.CheckSql("status"));
            t.HasCheckConstraint("ck_users_erased", "(status = 'erased') = (erased_at IS NOT NULL)");
            t.HasCheckConstraint("ck_users_locale", "locale IN ('pt-BR', 'en')");
        });
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.HasKey(r => new { r.UserId, r.Role });
        b.HasOne<User>().WithMany().HasForeignKey(r => r.GrantedBy).OnDelete(DeleteBehavior.SetNull);
        b.ToTable(t => t.HasCheckConstraint("ck_user_roles_role", "role IN ('admin', 'editor', 'member', 'socio')"));
    }
}
