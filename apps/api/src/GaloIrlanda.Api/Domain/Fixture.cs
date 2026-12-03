using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Partida do Atlético como a fonte externa informa (ADR 0020). Só o sync escreve aqui; cidade, local e RSVP
/// ficam no <see cref="Event"/> criado a partir dela.
/// </summary>
public sealed class Fixture : ITimestamped
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    /// <summary>Id na fonte, prefixado pelo provedor: <c>espn:401841339</c>.</summary>
    public required string ExternalId { get; init; }
    public DateTimeOffset StartsAt { get; set; }
    public required string Opponent { get; set; }
    /// <summary>O Atlético é o mandante?</summary>
    public bool IsHome { get; set; }
    public required string Competition { get; set; }
    /// <summary>Rodada ou fase como a fonte escreve ("38", "125"); não é interpretada.</summary>
    public string? Round { get; set; }
    public FixtureStatus Status { get; set; } = FixtureStatus.Scheduled;
    public DateTimeOffset SyncedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public enum FixtureStatus { Scheduled, Postponed, Cancelled, Finished }

internal sealed class FixtureConfiguration : IEntityTypeConfiguration<Fixture>
{
    public void Configure(EntityTypeBuilder<Fixture> b)
    {
        b.HasIndex(f => f.ExternalId).IsUnique();
        b.HasIndex(f => f.StartsAt);
        b.Property(f => f.ExternalId).HasMaxLength(40);
        b.Property(f => f.Opponent).HasMaxLength(80);
        b.Property(f => f.Competition).HasMaxLength(80);
        b.Property(f => f.Round).HasMaxLength(40);
        b.Property(f => f.Status).HasTextConversion();
        b.ToTable(t => t.HasCheckConstraint("ck_fixtures_status", EnumText<FixtureStatus>.CheckSql("status")));
    }
}
