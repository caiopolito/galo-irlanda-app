using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Features;

/// <summary>Os prefixos antigos continuam respondendo por uma versão (ADR 0030).</summary>
public sealed class LegacyPathsTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData("/api/socio/me", "/api/member/me")]
    [InlineData("/api/socio/benefits", "/api/member/benefits")]
    [InlineData("/api/conta", "/api/account")]
    public async Task Old_prefixes_answer_like_the_new_ones(string old, string renamed)
    {
        var (client, _) = await api.CreateMemberClientAsync();

        var before = await client.GetAsync(old, Ct);
        var after = await client.GetAsync(renamed, Ct);

        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.Equal(await after.Content.ReadAsStringAsync(Ct), await before.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Old_prefixes_keep_the_same_access_rules()
    {
        var anonymous = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/socio/me", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/conta/whatsapp", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/conta/delete", new DeleteAccount.Request("a@b.c", false), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/sociology", Ct)).StatusCode);
    }
}
