namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Respostas da ESPN de mentira, no formato de <c>teams/7632/schedule</c>.</summary>
public static class EspnJson
{
    public const string Atletico = "7632";

    /// <summary>Um jogo do Atlético; <paramref name="home"/> diz se ele é o mandante.</summary>
    public static string Game(
        string id, string opponent = "Bahia", DateTimeOffset? at = null, bool home = false,
        string status = "STATUS_SCHEDULED", string state = "pre", bool completed = false, bool timeValid = true,
        string season = "Semifinals")
    {
        var date = (at ?? new DateTimeOffset(2026, 11, 8, 0, 30, 0, TimeSpan.Zero)).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm'Z'");
        string Side(string teamId, string name, string homeAway) =>
            $$$"""{"id":"{{{teamId}}}","homeAway":"{{{homeAway}}}","team":{"displayName":"{{{name}}}"}}""";
        var sides = home
            ? Side(Atletico, "Atlético-MG", "home") + "," + Side("999", opponent, "away")
            : Side("999", opponent, "home") + "," + Side(Atletico, "Atlético-MG", "away");
        return $$$"""
            {"id":"{{{id}}}","date":"{{{date}}}","timeValid":{{{timeValid.ToString().ToLowerInvariant()}}},
             "seasonType":{"name":"{{{season}}}"},
             "competitions":[{"competitors":[{{{sides}}}],
              "status":{"type":{"name":"{{{status}}}","state":"{{{state}}}","completed":{{{completed.ToString().ToLowerInvariant()}}} } } }]}
            """;
    }

    public static string Finished(string id, string opponent = "Vasco da Gama", DateTimeOffset? at = null, bool home = true) =>
        Game(id, opponent, at, home, "STATUS_FULL_TIME", "post", true);

    public static string Schedule(params string[] games) => $$"""{"events":[{{string.Join(",", games)}}]}""";
}
