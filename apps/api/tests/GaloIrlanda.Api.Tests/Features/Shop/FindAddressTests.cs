using System.Net;
using System.Net.Http.Json;
using System.Text;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Features.Shop;
using GaloIrlanda.Api.Integrations.AwsLocation;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Tests.Features.Shop;

public sealed class FindAddressTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task An_account_gets_the_address_of_an_eircode()
    {
        api.Addresses.Result = new FoundAddress("29-31 Adelaide Road", null, "Dublin 2", "Dublin");
        var user = await api.CreateClientAsAsync(Roles.Member);

        var response = await Find(user, "d02x285");

        var found = await response.Content.ReadFromJsonAsync<FindAddress.Response>(Json.Options, Ct);
        Assert.Equal(("29-31 Adelaide Road", "Dublin 2", "Dublin"), (found!.Line1, found.Town, found.County));
        Assert.Equal("D02 X285", Assert.Single(api.Addresses.Asked));
    }

    [Fact]
    public async Task It_needs_an_account_and_a_valid_eircode()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var user = await api.CreateClientAsAsync(Roles.Member);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Find(anonymous, "D02 X285")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Find(user, "SW1A 1AA")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Find(user, "D02 X285")).StatusCode);
    }

    [Fact]
    public async Task Lookups_have_a_daily_limit_per_person()
    {
        api.Addresses.Result = new FoundAddress("1 Main Street", null, "Cork", "Cork");
        var user = await api.CreateClientAsAsync(Roles.Member);
        for (var i = 0; i < AddressLookupAllowance.PerUser; i++) await Find(user, "T12 X285");

        var over = await Find(user, "T12 X285");

        Assert.Equal(HttpStatusCode.NotFound, over.StatusCode);
        Assert.Equal(AddressLookupAllowance.PerUser, api.Addresses.Asked.Count);
        api.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(HttpStatusCode.OK, (await Find(user, "T12 X285")).StatusCode);
    }

    // O formato do exemplo da documentação da AWS para um Eircode.
    [Fact]
    public async Task The_aws_answer_becomes_an_irish_address()
    {
        var aws = new StubHandler("""
            {"ResultItems":[{"Address":{"PostalCode":"D02 X285","AddressNumber":"29-31","Street":"Adelaide Road",
            "Locality":"Dublin","District":"Dublin 2","SubRegion":{"Code":"D","Name":"County Dublin"}}}]}
            """);

        var found = await Lookup(aws).FindAsync("D02 X285", Ct);

        Assert.Equal(new FoundAddress("29-31 Adelaide Road", null, "Dublin 2", "Dublin"), found);
        Assert.Contains("\"IntendedUse\":\"Storage\"", aws.Sent);
        Assert.Contains("\"QueryComponents\":{\"PostalCode\":\"D02 X285\"}", aws.Sent);
    }

    [Theory]
    [InlineData("""{"ResultItems":[{"Address":{"PostalCode":"T12 AB12","Street":"Other Street"}}]}""", HttpStatusCode.OK)]
    [InlineData("""{"ResultItems":[]}""", HttpStatusCode.OK)]
    [InlineData("{}", HttpStatusCode.Forbidden)]
    public async Task Another_place_nothing_or_an_aws_error_gives_no_address(string json, HttpStatusCode status)
    {
        Assert.Null(await Lookup(new StubHandler(json, status)).FindAsync("D02 X285", Ct));
    }

    private Task<HttpResponseMessage> Find(HttpClient client, string eircode) =>
        client.PostAsJsonAsync("/api/account/shop/address", new FindAddress.Request(eircode), Ct);

    private static AwsAddressLookup Lookup(StubHandler handler) => new(
        new HttpClient(handler), Options.Create(new AwsLocationOptions { ApiKey = "chave" }),
        NullLogger<AwsAddressLookup>.Instance);

    private sealed class StubHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string Sent { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Sent = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
