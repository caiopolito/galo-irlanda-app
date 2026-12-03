using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.Fixtures;

public static class FixturesModule
{
    public static void MapFixturesEndpoints(this EndpointGroups groups)
    {
        ListFixtures.Map(groups.Admin.MapGroup("/fixtures").WithTags("Admin · Jogos"));
        ListFixtureSources.Map(groups.Internal);
        SyncFixtures.Map(groups.Internal);
    }
}
