using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Contato de quem excluiu a conta e pediu para continuar recebendo novidades: só nome, e-mail e a data do
/// consentimento (ADR 0028). Quem tem conta guarda o consentimento em <see cref="User.NewsletterConsentedAt"/>.
/// </summary>
public sealed class NewsletterSubscriber
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Email { get; init; }
    public required string Name { get; set; }
    public DateTimeOffset ConsentedAt { get; set; }
}

internal sealed class NewsletterSubscriberConfiguration : IEntityTypeConfiguration<NewsletterSubscriber>
{
    public void Configure(EntityTypeBuilder<NewsletterSubscriber> b)
    {
        b.Property(s => s.Email).HasColumnType("citext");
        b.HasIndex(s => s.Email).IsUnique();
        b.Property(s => s.Name).HasMaxLength(120);
    }
}
