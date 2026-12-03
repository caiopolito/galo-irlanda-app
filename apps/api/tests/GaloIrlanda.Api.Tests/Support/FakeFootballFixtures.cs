using GaloIrlanda.Api.Integrations.TheSportsDb;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Calendário de mentira: os testes dizem o que cada rodada devolve e quais ligas "caem".</summary>
public sealed class FakeFootballFixtures : IFootballFixtures
{
    private readonly Dictionary<(int League, string Round), List<RemoteFixture>> _rounds = [];

    public HashSet<int> FailingLeagues { get; } = [];
    public List<(int League, int Season, string Round)> Calls { get; } = [];

    public void Set(int leagueId, string round, params RemoteFixture[] fixtures) =>
        _rounds[(leagueId, round)] = [.. fixtures];

    public Task<IReadOnlyList<RemoteFixture>> GetRoundAsync(int leagueId, int season, string round, CancellationToken ct)
    {
        Calls.Add((leagueId, season, round));
        if (FailingLeagues.Contains(leagueId)) throw new HttpRequestException("TheSportsDB fora do ar.");
        return Task.FromResult<IReadOnlyList<RemoteFixture>>(
            _rounds.TryGetValue((leagueId, round), out var found) ? found : []);
    }

    public void Reset()
    {
        _rounds.Clear();
        FailingLeagues.Clear();
        Calls.Clear();
    }
}
