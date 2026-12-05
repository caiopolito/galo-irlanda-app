using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Features.Landing;
using GaloIrlanda.Api.Integrations.Turnstile;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Auth;

/// <summary>Cadastro sem pagamento (ADR 0026) e o grupo do WhatsApp só para contas (ADR 0027).</summary>
public sealed partial class SignupTests(ApiFactory api) : IAsyncLifetime
{
    private const string Address = "nova@teste.local";
    private const string Group = "https://chat.whatsapp.com/convite";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin", IsActive = true });
        await api.SeedAsync(new SiteSettings { WhatsappUrl = Group });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task<HttpResponseMessage> Ask(HttpClient client, string email = Address, string phone = "+353 85 123 4567",
        bool newsletter = false, string? returnTo = null) =>
        client.PostAsJsonAsync("/api/auth/signup",
            new Signup.Request("Nova da Silva", email, phone, "dub", newsletter, "token", returnTo), Json.Options, Ct);

    private Task<HttpResponseMessage> Confirm(HttpClient client, string token) =>
        client.PostAsJsonAsync("/api/auth/signup/confirm", new ConfirmSignup.Request(token), Json.Options, Ct);

    private string LastToken() => TokenPattern().Match(api.Email.Sent[^1].Text).Groups[1].Value;

    [GeneratedRegex(@"token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenPattern();

    [Fact]
    public async Task Nothing_becomes_a_user_before_the_link_is_opened()
    {
        var response = await Ask(api.CreateBrowserClient());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var email = Assert.Single(api.Email.Sent);
        Assert.Contains("https://site.teste/sign-up/confirm?token=", email.Text);
        await using var db = api.CreateDbContext();
        Assert.False(await db.Users.AnyAsync(Ct));
        Assert.Equal("+353851234567", (await db.SignupRequests.SingleAsync(Ct)).Phone);
    }

    [Fact]
    public async Task Confirming_creates_an_account_without_roles_and_signs_in_once()
    {
        var browser = api.CreateBrowserClient();
        await Ask(browser, newsletter: true);
        var token = LastToken();

        Assert.Equal(HttpStatusCode.NoContent, (await Confirm(browser, token)).StatusCode);

        var me = await browser.GetFromJsonAsync<GetMe.Response>("/api/auth/me", Json.Options, Ct);
        Assert.Equal((Address, "Nova"), (me!.Email, me.DisplayName));
        Assert.Empty(me.Roles);
        var group = await browser.GetFromJsonAsync<GetWhatsappGroup.Response>("/api/account/whatsapp", Json.Options, Ct);
        Assert.Equal(Group, group!.Url);
        await using var db = api.CreateDbContext();
        var user = await db.Users.SingleAsync(Ct);
        Assert.Equal(("Nova da Silva", "DUB", api.Clock.GetUtcNow()), (user.FullName, user.CityCode, user.NewsletterConsentedAt));
        Assert.False(await db.SignupRequests.AnyAsync(Ct));
        Assert.Equal(HttpStatusCode.BadRequest, (await Confirm(api.CreateBrowserClient(), token)).StatusCode);
    }

    [Fact]
    public async Task Confirmation_link_expires_after_a_day_and_the_cron_cleans_it()
    {
        var browser = api.CreateBrowserClient();
        await Ask(browser);
        var token = LastToken();
        api.Clock.Advance(Signup.Lifetime + TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.BadRequest, (await Confirm(browser, token)).StatusCode);
        var cron = api.CreateClient();
        cron.DefaultRequestHeaders.Add(InternalSecretFilter.HeaderName, "segredo-de-teste");
        await cron.PostAsync("/internal/cron/tick", null, Ct);
        await using var db = api.CreateDbContext();
        Assert.False(await db.SignupRequests.AnyAsync(Ct));
    }

    [Fact]
    public async Task Existing_account_gets_a_sign_in_link_and_the_same_answer()
    {
        var fresh = await (await Ask(api.CreateBrowserClient(), "outra@teste.local")).Content.ReadAsStringAsync(Ct);
        await api.SeedAsync(new User { Email = Address, DisplayName = "Antiga" });

        var response = await Ask(api.CreateBrowserClient(), Address.ToUpperInvariant(), returnTo: "/group");

        Assert.Equal(fresh, await response.Content.ReadAsStringAsync(Ct));
        Assert.Contains("https://site.teste/sign-in?token=", api.Email.Sent[^1].Text);
        Assert.Contains("&returnTo=%2Fgroup", api.Email.Sent[^1].Text);
        await using var db = api.CreateDbContext();
        Assert.False(await db.SignupRequests.AnyAsync(r => r.Email == Address, Ct));
    }

    [Theory]
    [InlineData("https://mal.example")]
    [InlineData("//mal.example")]
    [InlineData("/\\mal.example")]
    public async Task Links_never_return_to_another_site(string returnTo)
    {
        await Ask(api.CreateBrowserClient(), returnTo: returnTo);

        Assert.DoesNotContain("returnTo=", Assert.Single(api.Email.Sent).Text);
    }

    [Fact]
    public async Task Only_three_emails_go_to_the_same_address_in_a_row()
    {
        var browser = api.CreateBrowserClient();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Ask(browser)).StatusCode);
            api.Clock.Advance(TimeSpan.FromSeconds(61));
        }

        Assert.Equal(3, api.Email.Sent.Count);
    }

    [Fact]
    public async Task When_email_is_down_signup_says_so_for_new_and_existing_accounts_alike()
    {
        await api.SeedAsync(new User { Email = "antiga@teste.local", DisplayName = "Antiga" });
        api.Email.Fail = true;

        var fresh = await Ask(api.CreateBrowserClient(), "nova@teste.local");
        var existing = await Ask(api.CreateBrowserClient(), "antiga@teste.local");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, fresh.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, existing.StatusCode);
        await using (var db = api.CreateDbContext())
        {
            Assert.False(await db.SignupRequests.AnyAsync(Ct));
            Assert.False(await db.LoginTokens.AnyAsync(Ct));
        }

        api.Email.Fail = false;
        Assert.Equal(HttpStatusCode.OK, (await Ask(api.CreateBrowserClient(), "nova@teste.local")).StatusCode);
        Assert.Single(api.Email.Sent);
    }

    [Theory]
    [InlineData(TurnstileResult.Rejected, HttpStatusCode.BadRequest)]
    [InlineData(TurnstileResult.Unavailable, HttpStatusCode.ServiceUnavailable)]
    public async Task Signup_needs_to_pass_turnstile(TurnstileResult result, HttpStatusCode expected)
    {
        api.Turnstile.Result = result;

        Assert.Equal(expected, (await Ask(api.CreateBrowserClient())).StatusCode);
        Assert.Empty(api.Email.Sent);
    }

    [Fact]
    public async Task Phone_is_required()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Ask(api.CreateBrowserClient(), phone: "")).StatusCode);
    }

    [Fact]
    public async Task The_group_link_is_not_public()
    {
        var anonymous = api.CreateClient();

        var landing = await anonymous.GetFromJsonAsync<GetLanding.Response>("/api/public/landing", Json.Options, Ct);

        Assert.Null(landing!.Settings.WhatsappUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/account/whatsapp", Ct)).StatusCode);
    }
}
