using GaloIrlanda.Api.Integrations.Espn;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Calendário de mentira: os testes dizem o que cada competição devolve e quais "caem".</summary>
public sealed class FakeFootballFixtures : IFootballFixtures
{
    private readonly Dictionary<string, List<RemoteFixture>> _competitions = [];

    public HashSet<string> FailingLeagues { get; } = [];
    public List<string> Calls { get; } = [];

    public void Set(string leagueSlug, params RemoteFixture[] fixtures) =>
        _competitions[leagueSlug] = [.. fixtures];

    public Task<IReadOnlyList<RemoteFixture>> GetCompetitionAsync(string leagueSlug, CancellationToken ct)
    {
        Calls.Add(leagueSlug);
        if (FailingLeagues.Contains(leagueSlug)) throw new HttpRequestException("ESPN fora do ar.");
        return Task.FromResult<IReadOnlyList<RemoteFixture>>(
            _competitions.TryGetValue(leagueSlug, out var found) ? found : []);
    }

    public void Reset()
    {
        _competitions.Clear();
        FailingLeagues.Clear();
        Calls.Clear();
    }
}
