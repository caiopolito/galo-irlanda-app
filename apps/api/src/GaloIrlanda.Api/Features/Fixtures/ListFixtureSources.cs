using GaloIrlanda.Api.Integrations.Espn;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Fixtures;

/// <summary>
/// Diz ao workflow o que buscar na ESPN: as competições ligadas e os endereços de cada uma. Assim a lista mora só
/// em <see cref="FixtureCompetitions"/> (ADR 0023).
/// </summary>
public static class ListFixtureSources
{
    public sealed record Competition(string Name, string Slug, string[] Urls);

    public sealed record Response(Competition[] Competitions);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/fixtures/sources", Handle).WithName(nameof(ListFixtureSources));

    private static Ok<Response> Handle() =>
        TypedResults.Ok(new Response([
            .. FixtureCompetitions.All.Where(c => c.Enabled)
                .Select(c => new Competition(c.Name, c.Slug, EspnSchedule.Urls(c.Slug))),
        ]));
}
