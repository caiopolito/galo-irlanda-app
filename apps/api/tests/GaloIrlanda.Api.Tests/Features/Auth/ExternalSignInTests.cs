using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GaloIrlanda.Api.Tests.Features.Auth;

/// <summary>Entrar com Google e Apple, do botão até a sessão (ADR 0039).</summary>
public sealed class ExternalSignInTests : IAsyncLifetime
{
    private const string Gmail = "maria@gmail.com";
    private readonly ApiFactory _api;
    private readonly FakeIdentityProvider _google = new("https://google.teste", "google-id");
    private readonly FakeIdentityProvider _apple = new("https://apple.teste", "com.galo.teste");
    private readonly ECDsa _appleKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly WebApplicationFactory<Program> _host;

    public ExternalSignInTests(ApiFactory api)
    {
        _api = api;
        _host = api.WithWebHostBuilder(b =>
        {
            b.UseSetting("Auth:PublicApiUrl", "https://localhost");
            b.UseSetting("Auth:Google:ClientId", "google-id");
            b.UseSetting("Auth:Google:ClientSecret", "google-segredo");
            b.UseSetting("Auth:Apple:ServiceId", "com.galo.teste");
            b.UseSetting("Auth:Apple:TeamId", "TIME123456");
            b.UseSetting("Auth:Apple:KeyId", "CHAVE12345");
            // Como vai no Fly: o arquivo .p8 inteiro em base64.
            b.UseSetting("Auth:Apple:PrivateKey",
                Convert.ToBase64String(Encoding.ASCII.GetBytes(_appleKey.ExportPkcs8PrivateKeyPem())));
            b.ConfigureTestServices(services =>
            {
                Fake(services, ExternalProviders.Google, _google);
                Fake(services, ExternalProviders.Apple, _apple);
            });
        });
    }

    private static void Fake(IServiceCollection services, string scheme, FakeIdentityProvider provider) =>
        services.Configure<OpenIdConnectOptions>(scheme, options =>
        {
            options.Configuration = provider.Configuration;
            options.BackchannelHttpHandler = provider;
            // Cookies de correlação pelo relógio de verdade: o HttpClient descarta os vencidos pela data real.
            options.TimeProvider = TimeProvider.System;
        });

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _api.ResetAsync();

    public async ValueTask DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task First_google_sign_in_creates_an_account_without_a_phone()
    {
        _google.Claims = Person("g-1", "nova@gmail.com", name: "Nova Atleticana");
        var browser = Browser();

        var landed = await SignInWithGoogle(browser);

        Assert.Equal("https://site.teste/sign-in?returnTo=%2Faccount", landed);
        var account = await browser.GetFromJsonAsync<GetAccount.Response>("/api/account", Json.Options, Ct);
        Assert.Equal("nova@gmail.com", account!.Email);
        await using var db = _api.CreateDbContext();
        var user = await db.Users.Include(u => u.Roles).SingleAsync(Ct);
        Assert.Equal("Nova", user.DisplayName);
        Assert.Equal("Nova Atleticana", user.FullName);
        Assert.Null(user.Phone);
        Assert.Null(user.NewsletterConsentedAt);
        Assert.Empty(user.Roles);
        Assert.Equal("g-1", (await db.ExternalLogins.SingleAsync(Ct)).Subject);
        Assert.Empty(_api.Email.Sent);
    }

    [Fact]
    public async Task Existing_account_is_found_by_its_verified_email_and_then_by_subject()
    {
        var existing = new User { Email = Gmail, DisplayName = "Maria" };
        existing.Roles.Add(new UserRole { UserId = existing.Id, Role = Roles.Editor });
        await _api.SeedAsync(existing);
        _google.Claims = Person("g-2", "MARIA@gmail.com");

        var browser = Browser();
        var landed = await SignInWithGoogle(browser, returnTo: "/group", locale: "en");

        Assert.Equal("https://site.teste/en/sign-in?returnTo=%2Fgroup", landed);
        var me = await browser.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Ct);
        Assert.Equal([Roles.Editor], me!.Roles);

        // O e-mail mudou no Google: o que vale é o sub.
        _google.Claims = Person("g-2", "outro@gmail.com");
        await SignInWithGoogle(Browser());

        await using var db = _api.CreateDbContext();
        Assert.Equal(existing.Id, (await db.Users.SingleAsync(Ct)).Id);
        Assert.Equal(existing.Id, (await db.ExternalLogins.SingleAsync(Ct)).UserId);
    }

    [Fact]
    public async Task Google_does_not_hand_over_an_account_for_an_email_it_does_not_own()
    {
        await _api.SeedAsync(new User { Email = "dono@empresa.ie", DisplayName = "Dono" });
        _google.Claims = Person("g-3", "dono@empresa.ie");
        var browser = Browser();

        var landed = await SignInWithGoogle(browser);

        Assert.Equal("https://site.teste/sign-in?error=link", landed);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me", Ct)).StatusCode);
        await using var db = _api.CreateDbContext();
        Assert.False(await db.ExternalLogins.AnyAsync(Ct));

        // Com o domínio administrado pelo Google (claim "hd"), o endereço é dele.
        _google.Claims["hd"] = "empresa.ie";
        Assert.Equal("https://site.teste/sign-in", await SignInWithGoogle(Browser()));
    }

    [Theory]
    [InlineData(false, "https://site.teste/sign-in?error=email")]
    [InlineData(true, "https://site.teste/sign-in?error=account")]
    public async Task Unverified_email_or_disabled_account_does_not_get_in(bool verified, string expected)
    {
        await _api.SeedAsync(new User { Email = Gmail, DisplayName = "Maria", Status = UserStatus.Disabled });
        _google.Claims = Person("g-4", verified ? Gmail : "desconhecida@gmail.com", verified);
        var browser = Browser();

        Assert.Equal(expected, await SignInWithGoogle(browser));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me", Ct)).StatusCode);
        await using var db = _api.CreateDbContext();
        Assert.Equal(1, await db.Users.CountAsync(Ct));
    }

    [Fact]
    public async Task Apple_sends_the_name_once_and_gets_a_signed_client_secret()
    {
        _apple.RefreshToken = "refresh-do-site";
        _apple.Claims = new()
        {
            ["sub"] = "a-1", ["email"] = "xyz@privaterelay.appleid.com", ["email_verified"] = "true",
        };
        var browser = Browser();
        var (state, authorize) = await Start(browser, ExternalProviders.Apple, _apple);
        Assert.Equal("form_post", authorize["response_mode"]);
        Assert.Equal("openid email name", authorize["scope"]);

        var response = await browser.PostAsync("/auth/apple/callback", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = "codigo", ["state"] = state,
            ["user"] = """{"name":{"firstName":"Ana","lastName":"Souza"},"email":"xyz@privaterelay.appleid.com"}""",
        }), Ct);

        Assert.Equal("https://site.teste/sign-in?returnTo=%2Faccount", response.Headers.Location?.ToString());
        await using var db = _api.CreateDbContext();
        Assert.Equal("Ana Souza", (await db.Users.SingleAsync(Ct)).FullName);
        Assert.Equal("com.galo.teste", (await db.AppleTokens.SingleAsync(Ct)).ClientId);

        var secret = await new JsonWebTokenHandler().ValidateTokenAsync(_apple.TokenRequest["client_secret"],
            new TokenValidationParameters
            {
                ValidIssuer = "TIME123456",
                ValidAudience = "https://appleid.apple.com",
                IssuerSigningKey = new ECDsaSecurityKey(_appleKey) { KeyId = "CHAVE12345" },
            });
        Assert.True(secret.IsValid, secret.Exception?.Message);
        Assert.Equal("com.galo.teste", secret.Claims["sub"]);
    }

    [Fact]
    public async Task Giving_up_at_the_provider_returns_to_the_sign_in_page()
    {
        var browser = Browser();
        var (state, _) = await Start(browser, ExternalProviders.Google, _google, "/group");

        var response = await browser.GetAsync($"/auth/google/callback?error=access_denied&state={Uri.EscapeDataString(state)}", Ct);

        Assert.Equal("https://site.teste/sign-in?error=external&returnTo=%2Fgroup", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task A_callback_the_browser_did_not_start_is_refused()
    {
        var (state, _) = await Start(Browser(), ExternalProviders.Google, _google);

        // Outro navegador, sem o cookie de correlação.
        var response = await Browser().GetAsync($"/auth/google/callback?code=x&state={Uri.EscapeDataString(state)}", Ct);

        Assert.StartsWith("https://site.teste/sign-in?error=external", response.Headers.Location?.ToString());
        await using var db = _api.CreateDbContext();
        Assert.False(await db.Users.AnyAsync(Ct));
    }

    [Fact]
    public async Task Never_returns_to_another_site()
    {
        _google.Claims = Person("g-5", Gmail);

        var landed = await SignInWithGoogle(Browser(), returnTo: "//mal.example");

        Assert.Equal("https://site.teste/sign-in?returnTo=%2Faccount", landed);
    }

    [Fact]
    public async Task Deleting_the_account_drops_the_link()
    {
        _google.Claims = Person("g-6", Gmail);
        var browser = Browser();
        await SignInWithGoogle(browser);

        var deleted = await browser.PostAsJsonAsync("/api/account/delete", new DeleteAccount.Request(Gmail, false), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await using var db = _api.CreateDbContext();
        Assert.False(await db.ExternalLogins.AnyAsync(Ct));
    }

    [Fact]
    public async Task Only_configured_providers_are_offered()
    {
        var on = await _host.CreateClient().GetFromJsonAsync<ListSignInProviders.Response>("/api/auth/providers", Ct);
        var off = await _api.CreateClient().GetFromJsonAsync<ListSignInProviders.Response>("/api/auth/providers", Ct);

        Assert.Equal(new ListSignInProviders.Response(true, true), on);
        Assert.Equal(new ListSignInProviders.Response(false, false), off);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.CreateClient().GetAsync("/auth/google/start", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _host.CreateClient().GetAsync("/auth/outro/start", Ct)).StatusCode);
    }

    private static Dictionary<string, object> Person(string subject, string email, bool verified = true, string name = "Maria") =>
        new() { ["sub"] = subject, ["email"] = email, ["email_verified"] = verified, ["name"] = name };

    private HttpClient Browser()
    {
        var browser = _host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), HandleCookies = true, AllowAutoRedirect = false,
        });
        browser.DefaultRequestHeaders.Add(CsrfHeaderFilter.HeaderName, "1");
        return browser;
    }

    /// <summary>Aperta o botão: devolve o <c>state</c> e os parâmetros mandados ao provedor.</summary>
    private async Task<(string State, Dictionary<string, string> Query)> Start(
        HttpClient browser, string provider, FakeIdentityProvider fake, string? returnTo = null, string locale = "pt-BR")
    {
        var query = $"?ui-culture={locale}" + (returnTo is null ? "" : $"&returnTo={Uri.EscapeDataString(returnTo)}");
        var response = await browser.GetAsync($"/auth/{provider}/start{query}", Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var sent = QueryHelpers.ParseQuery(response.Headers.Location!.Query)
            .ToDictionary(p => p.Key, p => p.Value.ToString());
        Assert.Equal($"https://localhost/auth/{provider}/callback", sent["redirect_uri"]);
        fake.Nonce = sent["nonce"];
        return (sent["state"], sent);
    }

    /// <summary>O caminho inteiro; devolve para onde o navegador foi no fim.</summary>
    private async Task<string> SignInWithGoogle(HttpClient browser, string? returnTo = null, string locale = "pt-BR")
    {
        var (state, _) = await Start(browser, ExternalProviders.Google, _google, returnTo, locale);
        var response = await browser.GetAsync($"/auth/google/callback?code=codigo&state={Uri.EscapeDataString(state)}", Ct);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://localhost/auth/google/callback", _google.TokenRequest.GetValueOrDefault("redirect_uri"));
        return response.Headers.Location!.ToString();
    }
}
