using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Features.MemberArea;

/// <summary>Link de uso curto que o app abre no Safari para mostrar o diálogo "Adicionar à Apple Wallet".</summary>
public sealed class AppleWalletLinkTests(ApiFactory api) : IAsyncLifetime
{
    private const string LinkUrl = "/api/member/card/apple-wallet/link";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Member_gets_a_link_that_anyone_can_open_and_returns_the_pass()
    {
        var (member, _) = await api.CreateMemberClientAsync();

        var link = await member.GetFromJsonAsync<GetAppleWalletLink.Response>(LinkUrl, Json.Options, Ct);

        Assert.StartsWith("http://localhost:5137/api/public/apple-wallet/", link!.Url);
        // O Safari não tem a sessão do app: o endereço sozinho entrega o passe.
        var path = new Uri(link.Url).PathAndQuery;
        using var response = await api.CreateClient().GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.apple.pkpass", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Content.Headers.ContentDisposition);
    }

    [Fact]
    public async Task Link_expires_after_a_few_minutes()
    {
        var (member, _) = await api.CreateMemberClientAsync();
        var link = await member.GetFromJsonAsync<GetAppleWalletLink.Response>(LinkUrl, Json.Options, Ct);
        var path = new Uri(link!.Url).PathAndQuery;

        api.Clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(HttpStatusCode.NotFound, (await api.CreateClient().GetAsync(path, Ct)).StatusCode);
    }

    [Fact]
    public async Task Made_up_tokens_are_not_found()
    {
        var anonymous = api.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/public/apple-wallet/nada", Ct)).StatusCode);
    }

    [Fact]
    public async Task Only_members_get_a_link()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(LinkUrl, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync(LinkUrl, Ct)).StatusCode);
    }
}
