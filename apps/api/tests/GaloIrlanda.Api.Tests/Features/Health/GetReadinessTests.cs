using System.Net;
using GaloIrlanda.Api.Features.Health;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;

namespace GaloIrlanda.Api.Tests.Features.Health;

public sealed class GetReadinessTests(ApiFactory api)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task Answers_when_the_database_is_reachable(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), GetReadiness.Path);

        var response = await api.CreateClient().SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Fails_when_the_database_is_down()
    {
        await using var broken = api.WithWebHostBuilder(b => b.UseSetting(
            "ConnectionStrings:Db", "Host=localhost;Port=1;Database=x;Username=x;Password=x;Timeout=2"));
        using var request = new HttpRequestMessage(HttpMethod.Head, GetReadiness.Path);

        var response = await broken.CreateClient().SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
