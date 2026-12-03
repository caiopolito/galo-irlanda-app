using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GaloIrlanda.Api.Domain;

namespace GaloIrlanda.Api.Integrations.Espn;

/// <summary>Partida do Atlético numa competição, já no formato do nosso modelo. <c>Round</c> é a fase da fonte.</summary>
public sealed record RemoteFixture(
    string ExternalId, DateTimeOffset StartsAt, string Opponent, bool IsHome, string? Round, FixtureStatus Status);

/// <summary>
/// Calendário do Atlético na API pública da ESPN (ADR 0022, 0023). A API <b>não</b> chama a ESPN: ela responde 403
/// a IPs do Fly.io, então quem busca é o workflow do GitHub Actions, que entrega o JSON ao sync. Aqui só se diz
/// o que buscar e como ler. <c>teams/{id}/schedule</c> devolve a temporada inteira do time numa competição; com
/// <c>?fixture=true</c>, os jogos que ainda vão acontecer, mesmo de uma temporada que a primeira consulta ainda
/// não enxerga (o Mineiro de janeiro, por exemplo).
/// </summary>
public static class EspnSchedule
{
    public const string BaseUrl = "https://site.api.espn.com/apis/site/v2/sports/soccer/";
    /// <summary>Id do Atlético-MG na ESPN.</summary>
    public const string AtleticoTeamId = "7632";
    public const string ExternalIdPrefix = "espn:";

    /// <summary>O que buscar numa competição, nesta ordem: a temporada e depois os próximos jogos.</summary>
    public static string[] Urls(string leagueSlug)
    {
        var url = $"{BaseUrl}{leagueSlug}/teams/{AtleticoTeamId}/schedule";
        return [url, url + "?fixture=true"];
    }

    /// <summary>
    /// Junta as respostas de uma competição (temporada e próximos jogos). O mesmo jogo pode vir nas duas; vale a
    /// última, que é a mais recente.
    /// </summary>
    public static IReadOnlyList<RemoteFixture> Parse(IEnumerable<JsonElement> schedules) =>
        schedules
            .SelectMany(s => s.Deserialize<ScheduleResponse>()?.Events ?? [])
            .Where(IsPlayable)
            .Select(ToFixture)
            .GroupBy(f => f.ExternalId)
            .Select(g => g.Last())
            .OrderBy(f => f.StartsAt)
            .ToList();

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
