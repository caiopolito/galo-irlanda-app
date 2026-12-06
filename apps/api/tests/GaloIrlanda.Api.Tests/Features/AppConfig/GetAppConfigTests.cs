using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Features.AppConfig;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Features.AppConfig;

public sealed class GetAppConfigTests(ApiFactory api)
{
    [Fact]
    public async Task Anonymous_gets_the_configured_minimum_version()
    {
        var response = await api.CreateClient().GetAsync("/api/public/app-config", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<GetAppConfig.Response>(Json.Options, TestContext.Current.CancellationToken);
        Assert.Equal("1.2.0", body?.MinSupportedVersion);
    }
}
