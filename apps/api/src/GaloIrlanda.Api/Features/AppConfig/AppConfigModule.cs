using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.AppConfig;

public static class AppConfigModule
{
    public static void MapAppConfigEndpoints(this EndpointGroups groups) =>
        GetAppConfig.Map(groups.Public.WithTags("Público"));
}
