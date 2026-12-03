using System.Globalization;
using System.Net;
using System.Text.Json.Serialization;
using GaloIrlanda.Api.Domain;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.Espn;

public sealed class EspnOptions
{
    public string BaseUrl { get; set; } = "https://site.api.espn.com/apis/site/v2/sports/soccer/";
    /// <summary>Intervalo mínimo entre pedidos: a API não é documentada, então vamos devagar.</summary>
    public int MinIntervalMs { get; set; } = 500;
    public int MaxAttempts { get; set; } = 3;
}

/// <summary>Partida do Atlético numa competição, já no formato do nosso modelo. <c>Round</c> é a fase da fonte.</summary>
public sealed record RemoteFixture(
    string ExternalId, DateTimeOffset StartsAt, string Opponent, bool IsHome, string? Round, FixtureStatus Status);

/// <summary>Calendário de jogos de uma fonte externa (ADR 0022). Interface para os testes não saírem da máquina.</summary>
public interface IFootballFixtures
{
    /// <summary>
    /// Todos os jogos do Atlético numa competição: a temporada corrente (com resultados) e os próximos jogos que
    /// a fonte já tiver publicado, inclusive os da temporada seguinte. Vazio se ele não joga nela.
    /// </summary>
    Task<IReadOnlyList<RemoteFixture>> GetCompetitionAsync(string leagueSlug, CancellationToken ct);
}

/// <summary>
/// ESPN (API pública, não documentada). <c>teams/{id}/schedule</c> devolve a temporada inteira de um time numa
/// competição; com <c>?fixture=true</c> devolve os jogos que ainda vão acontecer, mesmo de uma temporada que a
/// primeira consulta ainda não enxerga (o Mineiro de janeiro, por exemplo).
/// </summary>
public sealed class EspnClient(
    HttpClient http, IOptions<EspnOptions> options, TimeProvider clock, ILogger<EspnClient> log) : IFootballFixtures
{
    /// <summary>Id do Atlético-MG na ESPN.</summary>
    public const string AtleticoTeamId = "7632";
    public const string ExternalIdPrefix = "espn:";

    private DateTimeOffset? _lastRequestAt;

    public async Task<IReadOnlyList<RemoteFixture>> GetCompetitionAsync(string leagueSlug, CancellationToken ct)
    {
        var url = $"{options.Value.BaseUrl.TrimEnd('/')}/{leagueSlug}/teams/{AtleticoTeamId}/schedule";
        var season = await GetAsync(url, ct);
        var upcoming = await GetAsync(url + "?fixture=true", ct);

        // O mesmo jogo pode vir nas duas respostas; a segunda é a mais recente.
        return season.Concat(upcoming)
            .Where(IsPlayable)
            .Select(ToFixture)
            .GroupBy(f => f.ExternalId)
            .Select(g => g.Last())
            .OrderBy(f => f.StartsAt)
            .ToList();
    }

    private async Task<List<RemoteEvent>> GetAsync(string url, CancellationToken ct)
    {
        var opts = options.Value;
        for (var attempt = 1; ; attempt++)
        {
            await WaitTurnAsync(opts.MinIntervalMs, ct);
            using var response = await http.GetAsync(url, ct);

            var retryable = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
            if (retryable && attempt < opts.MaxAttempts)
            {
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5 * attempt);
                log.LogWarning("ESPN respondeu {Status}; esperando {Wait} (tentativa {Attempt}).",
                    (int)response.StatusCode, wait, attempt);
                await Task.Delay(wait, clock, ct);
                continue;
            }

            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ScheduleResponse>(ct);
            return body?.Events ?? [];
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

    // Jogo sem horário confirmado fica de fora até ter data; sem os dois times, não dá para montar o jogo.
    private static bool IsPlayable(RemoteEvent e) =>
        e.TimeValid && e.Competitions is [{ Competitors.Count: 2 } c, ..] &&
        c.Competitors.Any(t => t.Id == AtleticoTeamId) && c.Competitors.Any(t => t.Id != AtleticoTeamId);

    private static RemoteFixture ToFixture(RemoteEvent e)
    {
        var competition = e.Competitions![0];
        var us = competition.Competitors!.First(t => t.Id == AtleticoTeamId);
        var them = competition.Competitors!.First(t => t.Id != AtleticoTeamId);
        // "date" vem em UTC, como "2026-12-03T00:30Z".
        var startsAt = DateTimeOffset.Parse(e.Date, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        return new RemoteFixture(
            ExternalIdPrefix + e.Id,
            startsAt,
            them.Team?.DisplayName ?? "[Adversário]",
            us.HomeAway == "home",
            RoundName(e.SeasonType?.Name),
            StatusOf(competition.Status?.Type));
    }

    private static FixtureStatus StatusOf(RemoteStatusType? type)
    {
        var name = type?.Name?.ToUpperInvariant() ?? "";
        if (name.Contains("POSTPONED")) return FixtureStatus.Postponed;
        if (name.Contains("CANCEL") || name.Contains("ABANDON")) return FixtureStatus.Cancelled;
        return type is { State: "post", Completed: true } ? FixtureStatus.Finished : FixtureStatus.Scheduled;
    }

    private static readonly Dictionary<string, string> Phases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Regular Season"] = "Fase de classificação",
        ["Group Stage"] = "Fase de grupos",
        ["First Round"] = "Primeira fase",
        ["Second Round"] = "Segunda fase",
        ["Third Round"] = "Terceira fase",
        ["Fourth Round"] = "Quarta fase",
        ["Fifth Round"] = "Quinta fase",
        ["Round of 32"] = "16 avos de final",
        ["Round of 16"] = "Oitavas de final",
        ["Quarterfinals"] = "Quartas de final",
        ["Semifinals"] = "Semifinal",
        ["Final"] = "Final",
    };

    /// <summary>Fase em português; o que a ESPN escrever e a gente não conhecer segue como veio.</summary>
    public static string? RoundName(string? raw)
    {
        raw = raw?.Trim();
        if (string.IsNullOrEmpty(raw)) return null;
        // "Playoffs - Semifinals" → só a fase.
        var phase = raw.Contains(" - ") ? raw[(raw.LastIndexOf(" - ", StringComparison.Ordinal) + 3)..] : raw;
        var name = Phases.TryGetValue(phase, out var known) ? known : raw;
        return name.Length > 40 ? name[..40] : name;
    }

    private sealed class ScheduleResponse
    {
        [JsonPropertyName("events")] public List<RemoteEvent>? Events { get; set; }
    }

    private sealed class RemoteEvent
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("date")] public string Date { get; set; } = "";
        [JsonPropertyName("timeValid")] public bool TimeValid { get; set; }
        [JsonPropertyName("seasonType")] public RemoteSeasonType? SeasonType { get; set; }
        [JsonPropertyName("competitions")] public List<RemoteCompetition>? Competitions { get; set; }
    }

    private sealed class RemoteSeasonType
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
    }

    private sealed class RemoteCompetition
    {
        [JsonPropertyName("competitors")] public List<RemoteCompetitor>? Competitors { get; set; }
        [JsonPropertyName("status")] public RemoteStatus? Status { get; set; }
    }

    private sealed class RemoteCompetitor
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("homeAway")] public string? HomeAway { get; set; }
        [JsonPropertyName("team")] public RemoteTeam? Team { get; set; }
    }

    private sealed class RemoteTeam
    {
        [JsonPropertyName("displayName")] public string? DisplayName { get; set; }
    }

    private sealed class RemoteStatus
    {
        [JsonPropertyName("type")] public RemoteStatusType? Type { get; set; }
    }

    private sealed class RemoteStatusType
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("state")] public string? State { get; set; }
        [JsonPropertyName("completed")] public bool Completed { get; set; }
    }
}

public static class EspnModule
{
    public static IServiceCollection AddEspn(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EspnOptions>(configuration.GetSection("Espn"));
        services.AddHttpClient<IFootballFixtures, EspnClient>(c => c.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
            });
        return services;
    }
}
