using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Integrations.TheSportsDb;

namespace GaloIrlanda.Api.Features.Fixtures;

public static class FixturesModule
{
    public static IServiceCollection AddFixtures(this IServiceCollection services, IConfiguration configuration) =>
        services.AddTheSportsDb(configuration);

    public static void MapFixturesEndpoints(this EndpointGroups groups)
    {
        ListFixtures.Map(groups.Admin.MapGroup("/fixtures").WithTags("Admin · Jogos"));
        SyncFixtures.Map(groups.Internal);
    }
}
