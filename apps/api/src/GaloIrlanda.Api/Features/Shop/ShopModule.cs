using GaloIrlanda.Api.Common.Http;

namespace GaloIrlanda.Api.Features.Shop;

public static class ShopModule
{
    public static IServiceCollection AddShop(this IServiceCollection services) => services
        .AddScoped<ShopOrders>()
        .AddSingleton<AddressLookupAllowance>();

    public static void MapShopEndpoints(this EndpointGroups groups)
    {
        ListShopProducts.Map(groups.Public.MapGroup("/shop").WithTags("Público"));

        var account = groups.Account.MapGroup("/shop");
        StartShopCheckout.Map(account);
        ListMyOrders.Map(account);
        FindAddress.Map(account);

        var admin = groups.Admin.MapGroup("/shop").WithTags("Admin · Loja");
        ListProducts.Map(admin);
        SaveProduct.Map(admin);
        OpenBatch.Map(admin);
        UpdateBatch.Map(admin);
        ListOrders.Map(admin);
        SetOrderStatus.Map(admin);
        ShopSettings.Map(admin);
    }
}
