namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Competição acompanhada e o código dela na ESPN (ADR 0022). <c>NumberedRounds</c>: pontos corridos, em que a
/// rodada é a ordem do jogo na temporada (a ESPN não informa o número).
/// </summary>
public sealed record FixtureCompetition(string Name, string Slug, bool NumberedRounds = false, bool Enabled = true);

public static class FixtureCompetitions
{
    public static readonly IReadOnlyList<FixtureCompetition> All =
    [
        new("Brasileirão", "bra.1", NumberedRounds: true),
        new("Copa do Brasil", "bra.copa_do_brazil"),
        new("Sul-Americana", "conmebol.sudamericana"),
        new("Campeonato Mineiro", "bra.camp.mineiro"),
        // O Galo não jogou a Libertadores de 2026; é só ligar quando voltar.
        new("Libertadores", "conmebol.libertadores", Enabled: false),
    ];
}
