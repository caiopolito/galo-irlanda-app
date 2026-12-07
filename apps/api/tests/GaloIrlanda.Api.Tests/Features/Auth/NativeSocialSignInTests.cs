using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace GaloIrlanda.Api.Tests.Features.Auth;

/// <summary>O app entra com o id_token do Google ou da Apple (ADR 0040).</summary>
public sealed class NativeSocialSignInTests : IAsyncLifetime
{
    private const string GoogleAudience = "ios.apps.googleusercontent.com";
    private const string AppleAudience = "com.galo.app";
    private const string Nonce = "valor-aleatorio-do-aparelho";

    private readonly ApiFactory _api;
    private readonly FakeIdentityProvider _google = new("https://accounts.google.teste", GoogleAudience);
    private readonly FakeIdentityProvider _apple = new("https://apple.teste", AppleAudience);
    private readonly WebApplicationFactory<Program> _host;

    public NativeSocialSignInTests(ApiFactory api)
    {
        _api = api;
        _host = api.WithWebHostBuilder(b =>
        {
            b.UseSetting("Auth:Google:IosClientId", GoogleAudience);
            b.UseSetting("Auth:Apple:AppId", AppleAudience);
            b.ConfigureTestServices(services =>
                services.AddSingleton<IProviderKeys>(new Keys(_google, _apple)));
        });
    }

    private sealed class Keys(FakeIdentityProvider google, FakeIdentityProvider apple) : IProviderKeys
    {
        public BaseConfigurationManager For(string provider) =>
            new StaticConfigurationManager<OpenIdConnectConfiguration>(
                provider == ExternalProviders.Google ? google.Configuration : apple.Configuration);
    }

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _api.ResetAsync();

    public async ValueTask DisposeAsync() => await _host.DisposeAsync();

    [Fact]
    public async Task First_google_sign_in_creates_the_account_and_returns_a_session()
    {
        var response = await SignIn("google", Google("g-1", "nova@gmail.com", "Nova Atleticana"));

        var session = await Read(response);
        Assert.True(session.Created);
        Assert.Equal("Nova", session.DisplayName);
        Assert.Empty(session.Roles);
        Assert.False(response.Headers.Contains("Set-Cookie"));

        var app = _host.CreateClient();
        app.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.SessionToken);
        var me = await app.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Ct);
        Assert.Equal("nova@gmail.com", me!.Email);

        var again = await Read(await SignIn("google", Google("g-1", "outro@gmail.com", "Nova")));
        Assert.False(again.Created);
        Assert.Equal(session.Id, again.Id);
    }

    [Fact]
    public async Task Someone_who_used_the_site_gets_the_same_account()
    {
        var user = new User { Email = "dono@empresa.ie", DisplayName = "Dono" };
        user.Roles.Add(new UserRole { UserId = user.Id, Role = Roles.Member });
        await _api.SeedAsync(user);
        await _api.SeedAsync(new ExternalLogin
        {
            Provider = "apple", Subject = "a-1", UserId = user.Id, CreatedAt = _api.Clock.GetUtcNow(),
        });

        var session = await Read(await SignIn("apple", Apple("a-1", "xyz@privaterelay.appleid.com")));

        Assert.Equal(user.Id, session.Id);
        Assert.Equal([Roles.Member], session.Roles);
    }

    [Fact]
    public async Task Apple_name_comes_from_the_app()
    {
        await Read(await SignIn("apple", Apple("a-2", "ana@icloud.com"), fullName: "Ana Souza"));

        await using var db = _api.CreateDbContext();
        Assert.Equal("Ana Souza", (await db.Users.SingleAsync(Ct)).FullName);
    }

    [Theory]
    [InlineData("audience")]
    [InlineData("issuer")]
    [InlineData("key")]
    [InlineData("expired")]
    [InlineData("nonce")]
    [InlineData("garbage")]
    public async Task A_token_that_is_not_for_this_sign_in_is_refused(string flaw)
    {
        using var otherKey = RSA.Create(2048);
        var claims = Claims("g-2", "alguem@gmail.com", flaw == "nonce" ? "outro-valor-qualquer-aqui" : Nonce);
        var token = flaw == "garbage" ? "nao-e-um-token" : _google.IdToken(
            flaw == "audience" ? "outro.apps.googleusercontent.com" : GoogleAudience,
            _api.Clock.GetUtcNow() - (flaw == "expired" ? TimeSpan.FromHours(1) : TimeSpan.Zero),
            claims,
            signedAs: flaw == "issuer" ? "https://mal.example" : null,
            key: flaw == "key" ? new RsaSecurityKey(otherKey) { KeyId = "teste" } : null);

        var response = await SignIn("google", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = _api.CreateDbContext();
        Assert.False(await db.Users.AnyAsync(Ct));
    }

    [Theory]
    [InlineData("dono@empresa.ie", true, UserStatus.Active, "código por e-mail desta vez")]
    [InlineData("dono@gmail.com", false, UserStatus.Active, "não confirmaram")]
    [InlineData("dono@gmail.com", true, UserStatus.Disabled, "desativada")]
    public async Task The_account_rules_of_the_site_apply(string email, bool verified, UserStatus status, string message)
    {
        await _api.SeedAsync(new User { Email = email, DisplayName = "Dono", Status = status });
        var claims = Claims("g-3", email, Nonce);
        claims["email_verified"] = verified;

        var response = await SignIn("google", _google.IdToken(GoogleAudience, _api.Clock.GetUtcNow(), claims));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync(Ct));
        await using var db = _api.CreateDbContext();
        Assert.False(await db.ExternalLogins.AnyAsync(Ct));
    }

    [Fact]
    public async Task Unknown_or_unconfigured_provider_and_bad_requests_are_refused()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await SignIn("outro", "x")).StatusCode);

        await using var off = _host.WithWebHostBuilder(b => b.UseSetting("Auth:Google:IosClientId", ""));
        Assert.Equal(HttpStatusCode.NotFound, (await Post(off.CreateClient(), "google", new("x", Nonce, null))).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Client(), "google", new("", "curto", null))).StatusCode);
    }

    [Fact]
    public async Task Deleting_the_account_revokes_the_access_given_to_apple()
    {
        var session = await Read(await Post(Client(), "apple",
            new(Apple("a-9", "sai@icloud.com"), Nonce, null, "codigo:a-9")));
        await using (var db = _api.CreateDbContext())
        {
            var stored = await db.AppleTokens.SingleAsync(Ct);
            Assert.Equal(AppleAudience, stored.ClientId);
            Assert.DoesNotContain("refresh-a-9", stored.RefreshToken);
        }

        var app = Client();
        app.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.SessionToken);
        app.DefaultRequestHeaders.Add(CsrfHeaderFilter.HeaderName, "1");
        var deleted = await app.PostAsJsonAsync(
            "/api/account/delete", new DeleteAccount.Request("sai@icloud.com", false), Ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal([(AppleAudience, "refresh-a-9")], _api.AppleTokens.Revoked);
        await using var after = _api.CreateDbContext();
        Assert.False(await after.AppleTokens.AnyAsync(Ct));
    }

    [Theory]
    [InlineData("codigo-vencido")]
    [InlineData("codigo:outra-pessoa")]
    public async Task A_code_that_does_not_help_still_lets_the_person_in(string code)
    {
        await Read(await Post(Client(), "apple", new(Apple("a-10", "ok@icloud.com"), Nonce, null, code)));

        await using var db = _api.CreateDbContext();
        Assert.False(await db.AppleTokens.AnyAsync(Ct));
    }

    private static Dictionary<string, object> Claims(string subject, string email, string nonce) => new()
    {
        ["sub"] = subject,
        ["email"] = email,
        ["email_verified"] = true,
        ["nonce"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(nonce))),
    };

    private string Google(string subject, string email, string name)
    {
        var claims = Claims(subject, email, Nonce);
        claims["name"] = name;
        return _google.IdToken(GoogleAudience, _api.Clock.GetUtcNow(), claims);
    }

    private string Apple(string subject, string email)
    {
        var claims = Claims(subject, email, Nonce);
        // A Apple manda a claim como texto.
        claims["email_verified"] = "true";
        return _apple.IdToken(AppleAudience, _api.Clock.GetUtcNow(), claims);
    }

    private HttpClient Client() => _host.CreateClient();

    private Task<HttpResponseMessage> SignIn(string provider, string token, string? fullName = null) =>
        Post(Client(), provider, new(token, Nonce, fullName));

    private async Task<HttpResponseMessage> Post(HttpClient client, string provider, SignInWithIdToken.Request body)
    {
        client.DefaultRequestHeaders.Add(CsrfHeaderFilter.HeaderName, "1");
        return await client.PostAsJsonAsync($"/api/auth/native/{provider}", body, Ct);
    }

    private async Task<SignInWithIdToken.Response> Read(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SignInWithIdToken.Response>(Json.Options, Ct))!;
    }
}
