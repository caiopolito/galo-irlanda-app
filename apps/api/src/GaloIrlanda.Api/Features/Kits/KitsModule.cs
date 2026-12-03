using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.Kits;

public static class KitsModule
{
    public static void MapKitsEndpoints(this EndpointGroups groups)
    {
        var admin = groups.Admin.MapGroup("/kits").WithTags("Admin · Kits");
        ListKitOrders.Map(admin);
        SetKitDelivery.Map(admin);
    }
}
