using GaloIrlanda.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Quantos e-mails de acesso um endereço pode pedir (link mágico e confirmação de cadastro). A cota de envio é
/// uma só para o site: ninguém pode gastá-la insistindo num endereço.
/// </summary>
public static class EmailAllowance
{
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan Day = TimeSpan.FromHours(24);
    public const int MaxPerWindow = 3;
    public const int MaxPerDay = 6;

    /// <summary><paramref name="sentToday"/>: quando saíram os e-mails para o endereço nas últimas 24 horas.</summary>
    public static bool Allows(IReadOnlyCollection<DateTimeOffset> sentToday, DateTimeOffset now) =>
        sentToday.Count < MaxPerDay
        && !sentToday.Any(at => at > now - Cooldown)
        && sentToday.Count(at => at > now - Window) < MaxPerWindow;

    /// <summary>
    /// Um pedido por vez para o mesmo endereço, até o fim da transação: sem isto, pedidos simultâneos contam
    /// antes de qualquer um gravar e passam todos.
    /// </summary>
    public static Task LockAsync(AppDbContext db, string address, CancellationToken ct)
    {
        var key = address.ToLowerInvariant();
        return db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
    }
}
