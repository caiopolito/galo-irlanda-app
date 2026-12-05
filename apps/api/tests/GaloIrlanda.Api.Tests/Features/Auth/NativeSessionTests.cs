using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Auth;

/// <summary>Sessão do app nativo: token no lugar do cookie, na mesma tabela (ADR 0035).</summary>
public sealed class NativeSessionTests(ApiFactory api) : IAsyncLifetime
{
    private const string Address = "app@teste.local";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        var user = new User { Email = Address, DisplayName = "Appeira" };
        user.Roles.Add(new UserRole { UserId = user.Id, Role = Roles.Editor });
        await api.SeedAsync(user);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_app_gets_a_token_instead_of_a_cookie_and_uses_it()
    {
        var phone = Phone();
        phone.DefaultRequestHeaders.UserAgent.ParseAdd("GaloApp/1.0");
        var response = await SignInAsync(phone);

        Assert.False(response.Headers.Contains("Set-Cookie"));
        var body = await response.Content.ReadFromJsonAsync<ConsumeMagicLink.Response>(Json.Options, Ct);
        Use(phone, body!.SessionToken!);
        var me = await phone.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Ct);
        Assert.Equal(Address, me!.Email);
        Assert.Equal([Roles.Editor], me.Roles);

        await using var db = api.CreateDbContext();
        var session = await db.Sessions.SingleAsync(Ct);
        Assert.Equal("GaloApp/1.0", session.UserAgent);
        Assert.Equal(32, session.TokenHash.Length);
    }

    [Fact]
    public async Task Logging_out_revokes_the_token()
    {
        var phone = await SignedInPhoneAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await phone.PostAsync("/api/auth/logout", null, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Logout_everywhere_reaches_the_app_too()
    {
        var phone = await SignedInPhoneAsync();
        api.Clock.Advance(EmailAllowance.Cooldown + TimeSpan.FromSeconds(1));
        var other = await SignedInPhoneAsync();

        await other.PostAsync("/api/auth/logout-everywhere", null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Idle_sessions_and_disabled_users_lose_access()
    {
        var phone = await SignedInPhoneAsync();
        await using (var db = api.CreateDbContext())
            await db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Disabled), Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me", Ct)).StatusCode);

        await using (var db = api.CreateDbContext())
        {
            await db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Active), Ct);
            // O relógio falso é de todos os testes: vence a sessão no banco em vez de avançar um mês.
            var past = api.Clock.GetUtcNow().AddSeconds(-1);
            await db.Sessions.ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, past), Ct);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task An_invented_token_is_refused_and_roles_still_apply()
    {
        var stranger = Phone();
        Use(stranger, "inventado");
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/api/auth/me", Ct)).StatusCode);

        var phone = await SignedInPhoneAsync();
        Assert.Equal(HttpStatusCode.OK, (await phone.GetAsync("/api/admin/cities", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await phone.GetAsync("/api/member/card", Ct)).StatusCode);
    }

    [Fact]
    public async Task Changes_still_need_the_csrf_header()
    {
        var phone = await SignedInPhoneAsync();
        phone.DefaultRequestHeaders.Remove(CsrfHeaderFilter.HeaderName);

        var response = await phone.PostAsync("/api/auth/logout", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Only_the_app_value_is_accepted_as_client()
    {
        var response = await Phone().PostAsJsonAsync(
            "/api/auth/magic-link/consume", new ConsumeMagicLink.Request("qualquer", "outro"), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Confirming_a_signup_from_the_app_returns_a_token()
    {
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
        var phone = Phone();
        await phone.PostAsJsonAsync("/api/auth/signup",
            new Signup.Request("Nova Pessoa", "nova@teste.local", "+353871234567", "dub", false, "ok"), Ct);
        var token = api.Email.Sent.Single().Text.Split("token=")[1].Split(['&', '\n', '\r'])[0];

        var response = await phone.PostAsJsonAsync(
            "/api/auth/signup/confirm", new ConfirmSignup.Request(token, NativeSession.Client), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ConfirmSignup.Response>(Json.Options, Ct);
        Use(phone, body!.SessionToken);
        Assert.Equal("nova@teste.local", (await phone.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Ct))!.Email);
    }

    /// <summary>O app: sem cookies, com o header anti-CSRF (ADR 0035).</summary>
    private HttpClient Phone()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(CsrfHeaderFilter.HeaderName, "1");
        return client;
    }

    private static void Use(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private async Task<HttpResponseMessage> SignInAsync(HttpClient phone)
    {
        await phone.PostAsJsonAsync("/api/auth/magic-link", new RequestMagicLink.Request(Address), Ct);
        var response = await phone.PostAsJsonAsync("/api/auth/magic-link/consume",
            new ConsumeMagicLink.Request(api.Email.LastTokenFor(Address), NativeSession.Client), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response;
    }

    private async Task<HttpClient> SignedInPhoneAsync()
    {
        var phone = Phone();
        var body = await (await SignInAsync(phone)).Content.ReadFromJsonAsync<ConsumeMagicLink.Response>(Json.Options, Ct);
        Use(phone, body!.SessionToken!);
        return phone;
    }
}
