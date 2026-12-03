using System.Globalization;
using System.Net;
using System.Text.Json.Serialization;
using GaloIrlanda.Api.Domain;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.TheSportsDb;

public sealed class TheSportsDbOptions
{
    public string BaseUrl { get; set; } = "https://www.thesportsdb.com/api/v1/json/";
    /// <summary>A chave pública de demonstração (123) não é segredo; um plano pago traria uma própria.</summary>
    public string ApiKey { get; set; } = "123";
    /// <summary>Intervalo mínimo entre pedidos: o plano grátis aceita 30 por minuto e já devolveu 429 antes disso.</summary>
    public int MinIntervalMs { get; set; } = 4000;
    public int MaxAttempts { get; set; } = 4;
}

/// <summary>Partida do Atlético numa rodada, já no formato do nosso modelo.</summary>
public sealed record RemoteFixture(
    string ExternalId, DateTimeOffset StartsAt, string Opponent, bool IsHome, string? Round, FixtureStatus Status);

/// <summary>Calendário de jogos de uma fonte externa (ADR 0020). Interface para os testes não saírem da máquina.</summary>
public interface IFootballFixtures
{
    /// <summary>Jogos do Atlético numa rodada ou fase de uma competição; vazio se ele não jogou nela.</summary>
    Task<IReadOnlyList<RemoteFixture>> GetRoundAsync(int leagueId, int season, string round, CancellationToken ct);
}

/// <summary>
/// TheSportsDB. Só <c>eventsround</c> devolve a rodada inteira no plano grátis, então o calendário é montado
/// rodada a rodada. Os pedidos são espaçados e o <c>429</c> espera o <c>retry-after</c> da Cloudflare.
/// </summary>
public sealed class TheSportsDbClient(
    HttpClient http, IOptions<TheSportsDbOptions> options, TimeProvider clock, ILogger<TheSportsDbClient> log)
    : IFootballFixtures
{
    /// <summary>Id do Clube Atlético Mineiro no TheSportsDB.</summary>
    public const string AtleticoTeamId = "134299";
    public const string ExternalIdPrefix = "tsdb:";

    private DateTimeOffset? _lastRequestAt;

    public async Task<IReadOnlyList<RemoteFixture>> GetRoundAsync(
        int leagueId, int season, string round, CancellationToken ct)
    {
        var opts = options.Value;
        var url = $"{opts.BaseUrl.TrimEnd('/')}/{opts.ApiKey}/eventsround.php" +
                  $"?id={leagueId}&r={Uri.EscapeDataString(round)}&s={season}";

        var response = await SendAsync(url, opts, ct);
        var events = response.Events ?? [];
        return events.Where(IsAtletico).Select(ToFixture).ToList();
    }

    private async Task<EventsResponse> SendAsync(string url, TheSportsDbOptions opts, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            await WaitTurnAsync(opts.MinIntervalMs, ct);
            using var response = await http.GetAsync(url, ct);

            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < opts.MaxAttempts)
            {
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(20);
                log.LogWarning("TheSportsDB respondeu 429; esperando {Wait} (tentativa {Attempt}).", wait, attempt);
                await Task.Delay(wait + TimeSpan.FromSeconds(1), clock, ct);
                continue;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<EventsResponse>(ct) ?? new EventsResponse();
        }
    }

    private async Task WaitTurnAsync(int minIntervalMs, CancellationToken ct)
    {
        if (_lastRequestAt is { } last && minIntervalMs > 0)
        {
            var wait = last.AddMilliseconds(minIntervalMs) - clock.GetUtcNow();
            if (wait > TimeSpan.Zero) await Task.Delay(wait, clock, ct);
        }
        _lastRequestAt = clock.GetUtcNow();
    }

    // Jogo sem horário na fonte (ainda não marcado) fica de fora até ter data.
    private static bool IsAtletico(RemoteEvent e) =>
        e.Timestamp is not null && (e.HomeTeamId == AtleticoTeamId || e.AwayTeamId == AtleticoTeamId);

    private static RemoteFixture ToFixture(RemoteEvent e)
    {
        var isHome = e.HomeTeamId == AtleticoTeamId;
        // strTimestamp vem em UTC, sem o "Z".
        var startsAt = DateTimeOffset.Parse(e.Timestamp!, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        return new RemoteFixture(
            ExternalIdPrefix + e.Id,
            startsAt,
            (isHome ? e.AwayTeam : e.HomeTeam) ?? "[Adversário]",
            isHome,
            e.Round,
            StatusOf(e));
    }

    private static FixtureStatus StatusOf(RemoteEvent e)
    {
        if (string.Equals(e.Postponed, "yes", StringComparison.OrdinalIgnoreCase)) return FixtureStatus.Postponed;
        return e.Status?.Trim().ToUpperInvariant() switch
        {
            "FT" or "AET" or "PEN" or "AWD" or "MATCH FINISHED" => FixtureStatus.Finished,
            "PST" or "POSTPONED" => FixtureStatus.Postponed,
            "CANC" or "CANCELLED" or "CANCELED" or "ABD" or "ABANDONED" => FixtureStatus.Cancelled,
            _ => FixtureStatus.Scheduled,
        };
    }

    private sealed class EventsResponse
    {
        [JsonPropertyName("events")] public List<RemoteEvent>? Events { get; set; }
    }

    private sealed class RemoteEvent
    {
        [JsonPropertyName("idEvent")] public string Id { get; set; } = "";
        [JsonPropertyName("strTimestamp")] public string? Timestamp { get; set; }
        [JsonPropertyName("idHomeTeam")] public string? HomeTeamId { get; set; }
        [JsonPropertyName("idAwayTeam")] public string? AwayTeamId { get; set; }
        [JsonPropertyName("strHomeTeam")] public string? HomeTeam { get; set; }
        [JsonPropertyName("strAwayTeam")] public string? AwayTeam { get; set; }
        [JsonPropertyName("intRound")] public string? Round { get; set; }
        [JsonPropertyName("strStatus")] public string? Status { get; set; }
        [JsonPropertyName("strPostponed")] public string? Postponed { get; set; }
    }
}

public static class TheSportsDbModule
{
    public static IServiceCollection AddTheSportsDb(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TheSportsDbOptions>(configuration.GetSection("TheSportsDb"));
        services.AddHttpClient<IFootballFixtures, TheSportsDbClient>(c => c.Timeout = TimeSpan.FromSeconds(30));
        return services;
    }
}
