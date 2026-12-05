using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Auth;

/// <summary>Entrar no app com o código de 6 dígitos do e-mail (ADR 0040).</summary>
public sealed partial class SignInCodeTests(ApiFactory api) : IAsyncLifetime
{
    private const string Address = "codigo@teste.local";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new User { Email = Address, DisplayName = "Codigueira" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_code_from_the_email_opens_an_app_session_once()
    {
        var phone = Phone();
        var code = await RequestCodeAsync(phone);

        var response = await TryAsync(phone, code, "CODIGO@teste.local");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var body = await response.Content.ReadFromJsonAsync<ConsumeSignInCode.Response>(Json.Options, Ct);
        phone.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.SessionToken);
        Assert.Equal(Address, (await phone.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Ct))!.Email);

        Assert.Equal(HttpStatusCode.BadRequest, (await TryAsync(Phone(), code)).StatusCode);
        // O link do mesmo e-mail também foi gasto.
        var link = await Phone().PostAsJsonAsync(
            "/api/auth/magic-link/consume", new ConsumeMagicLink.Request(api.Email.LastTokenFor(Address)), Ct);
        Assert.Equal(HttpStatusCode.BadRequest, link.StatusCode);
    }

    [Fact]
    public async Task Website_requests_get_no_code()
    {
        await Phone().PostAsJsonAsync("/api/auth/magic-link", new RequestMagicLink.Request(Address), Ct);

        Assert.DoesNotContain("no app:", api.Email.Sent.Single().Text);
        await using var db = api.CreateDbContext();
        Assert.Null((await db.LoginTokens.SingleAsync(Ct)).CodeHash);
    }

    [Fact]
    public async Task Five_wrong_guesses_burn_the_code_but_not_the_link()
    {
        var phone = Phone();
        var code = await RequestCodeAsync(phone);
        var wrong = code == "000000" ? "000001" : "000000";

        for (var i = 0; i < ConsumeSignInCode.MaxAttempts; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await TryAsync(phone, wrong)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await TryAsync(phone, code)).StatusCode);
        var link = await phone.PostAsJsonAsync(
            "/api/auth/magic-link/consume", new ConsumeMagicLink.Request(api.Email.LastTokenFor(Address)), Ct);
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
    }

    [Fact]
    public async Task Simultaneous_guesses_do_not_get_extra_tries()
    {
        var code = await RequestCodeAsync(Phone());
        var wrong = code == "000000" ? "000001" : "000000";

        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => TryAsync(Phone(), wrong)));

        await using var db = api.CreateDbContext();
        Assert.Equal(ConsumeSignInCode.MaxAttempts, (await db.LoginTokens.SingleAsync(Ct)).CodeAttempts);
    }

    [Fact]
    public async Task Expired_unknown_and_badly_typed_codes_are_refused_alike()
    {
        var phone = Phone();
        var code = await RequestCodeAsync(phone);
        var unknown = await TryAsync(phone, code, "ninguem@teste.local");
        await using (var db = api.CreateDbContext())
        {
            var past = api.Clock.GetUtcNow().AddSeconds(-1);
            await db.LoginTokens.ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, past), Ct);
        }

        var expired = await TryAsync(phone, code);

        Assert.Equal(HttpStatusCode.BadRequest, expired.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await TryAsync(phone, "12ab")).StatusCode);
    }

    private HttpClient Phone()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(CsrfHeaderFilter.HeaderName, "1");
        return client;
    }

    private async Task<string> RequestCodeAsync(HttpClient phone)
    {
        await phone.PostAsJsonAsync(
            "/api/auth/magic-link", new RequestMagicLink.Request(Address, Client: NativeSession.Client), Ct);
        return CodePattern().Match(api.Email.Sent.Last().Text).Groups[1].Value;
    }

    private Task<HttpResponseMessage> TryAsync(HttpClient phone, string code, string email = Address) =>
        phone.PostAsJsonAsync("/api/auth/magic-link/code", new ConsumeSignInCode.Request(email, code), Ct);

    [GeneratedRegex(@"no app: (\d{6})")]
    private static partial Regex CodePattern();
}
