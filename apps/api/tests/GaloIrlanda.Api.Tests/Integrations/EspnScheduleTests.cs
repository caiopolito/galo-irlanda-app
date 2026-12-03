using System.Text.Json;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Espn;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Integrations;

public sealed class EspnScheduleTests
{
    private static JsonElement Json(string body) => JsonDocument.Parse(body).RootElement;

    private static readonly JsonElement Season = Json(EspnJson.Schedule(
        EspnJson.Finished("1", "Vasco da Gama", new(2026, 11, 29, 22, 30, 0, TimeSpan.Zero)),
        EspnJson.Game("2", "Bahia", new(2026, 12, 3, 0, 30, 0, TimeSpan.Zero)),
        EspnJson.Game("3", "Santos", new(2026, 12, 5, 20, 0, 0, TimeSpan.Zero), home: true, timeValid: false),
        EspnJson.Game("4", "Fluminense", new(2026, 12, 8, 20, 0, 0, TimeSpan.Zero), home: true, status: "STATUS_POSTPONED"),
        EspnJson.Game("5", "Botafogo", new(2026, 12, 9, 20, 0, 0, TimeSpan.Zero), home: true, status: "STATUS_CANCELED")));

    private static readonly JsonElement Upcoming = Json(EspnJson.Schedule(
        EspnJson.Game("2", "Bahia", new(2026, 12, 3, 1, 0, 0, TimeSpan.Zero)),
        EspnJson.Game("6", "Itabirito", new(2027, 1, 6, 23, 0, 0, TimeSpan.Zero), season: "Regular Season")));

    [Fact]
    public void Merges_the_season_with_the_upcoming_games_and_maps_each_game()
    {
        var fixtures = EspnSchedule.Parse([Season, Upcoming]);

        Assert.Equal(["espn:1", "espn:2", "espn:4", "espn:5", "espn:6"], fixtures.Select(f => f.ExternalId));
        Assert.Equal(("Vasco da Gama", true, FixtureStatus.Finished), (fixtures[0].Opponent, fixtures[0].IsHome, fixtures[0].Status));
        Assert.Equal(("Bahia", false, FixtureStatus.Scheduled), (fixtures[1].Opponent, fixtures[1].IsHome, fixtures[1].Status));
        Assert.Equal(FixtureStatus.Postponed, fixtures[2].Status);
        Assert.Equal(FixtureStatus.Cancelled, fixtures[3].Status);
        Assert.Equal(new DateTimeOffset(2027, 1, 6, 23, 0, 0, TimeSpan.Zero), fixtures[4].StartsAt);
        Assert.Equal("Fase de classificação", fixtures[4].Round);
    }

    [Fact]
    public void The_game_in_both_answers_comes_once_with_the_latest_kickoff()
    {
        var fixtures = EspnSchedule.Parse([Season, Upcoming]);

        var bahia = Assert.Single(fixtures, f => f.ExternalId == "espn:2");
        Assert.Equal(new DateTimeOffset(2026, 12, 3, 1, 0, 0, TimeSpan.Zero), bahia.StartsAt);
    }

    [Fact]
    public void Skips_games_without_a_confirmed_time()
    {
        var fixtures = EspnSchedule.Parse([Season]);

        Assert.DoesNotContain(fixtures, f => f.ExternalId == "espn:3");
    }

    [Fact]
    public void Empty_or_odd_answers_give_no_games()
    {
        Assert.Empty(EspnSchedule.Parse([Json("""{"events":[]}"""), Json("{}")]));
    }

    [Fact]
    public void Urls_ask_the_season_schedule_and_then_the_upcoming_games_of_the_team()
    {
        Assert.Equal(
            ["https://site.api.espn.com/apis/site/v2/sports/soccer/bra.1/teams/7632/schedule",
             "https://site.api.espn.com/apis/site/v2/sports/soccer/bra.1/teams/7632/schedule?fixture=true"],
            EspnSchedule.Urls("bra.1"));
    }

    [Theory]
    [InlineData("Fifth Round", "Quinta fase")]
    [InlineData("Group Stage", "Fase de grupos")]
    [InlineData("Quarterfinals", "Quartas de final")]
    [InlineData("Semifinals", "Semifinal")]
    [InlineData("Playoffs - Semifinals", "Semifinal")]
    [InlineData("Regular Season", "Fase de classificação")]
    [InlineData("Knockout Round Playoffs", "Knockout Round Playoffs")]
    public void Translates_the_phase_names_it_knows_and_keeps_the_rest(string raw, string expected) =>
        Assert.Equal(expected, EspnSchedule.RoundName(raw));
}
