namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Competição acompanhada no TheSportsDB e as rodadas/fases a consultar (ADR 0020). As copas usam códigos
/// reservados da fonte para o mata-mata (16 oitavas, 125 quartas, 150 semi, 200 final...), por isso a lista é
/// explícita; a rodada "0" da Copa do Brasil junta várias fases.
/// </summary>
public sealed record FixtureCompetition(string Name, int LeagueId, IReadOnlyList<string> Rounds, bool Enabled = true);

/// <summary>Um pedaço do sync: algumas rodadas de uma competição, pequeno o bastante para uma requisição só.</summary>
public sealed record FixtureBatch(FixtureCompetition Competition, IReadOnlyList<string> Rounds);

public static class FixtureCompetitions
{
    /// <summary>
    /// Rodadas por requisição. Com 4 s entre pedidos, 5 rodadas levam uns 20 s, o que deixa folga para um 429 (o retry-after passa de 20 s); a Cloudflare corta a resposta
    /// em ~100 s (524), então o sync inteiro não cabe numa chamada só.
    /// </summary>
    public const int RoundsPerBatch = 5;

    private static readonly string[] Knockout = ["16", "32", "125", "150", "160", "170", "200"];

    public static readonly IReadOnlyList<FixtureCompetition> All =
    [
        new("Brasileirão", 4351, Enumerable.Range(1, 38).Select(r => r.ToString()).ToArray()),
        new("Copa do Brasil", 4725, ["0", "1", "64", "128", .. Knockout]),
        new("Sul-Americana", 4724, ["1", "2", "3", "4", "5", "6", .. Knockout]),
        // O Galo não jogou a Libertadores de 2026; é só ligar quando voltar.
        new("Libertadores", 4501, ["1", "2", "3", "4", "5", "6", .. Knockout], Enabled: false),
    ];

    /// <summary>As competições ligadas, em lotes na ordem em que o sync os percorre (<c>step</c> = posição).</summary>
    public static IReadOnlyList<FixtureBatch> Batches { get; } =
    [
        .. All.Where(c => c.Enabled)
            .SelectMany(c => c.Rounds.Chunk(RoundsPerBatch).Select(rounds => new FixtureBatch(c, rounds))),
    ];
}
