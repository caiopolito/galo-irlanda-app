using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Features.Users;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features;

/// <summary>Português e inglês (ADR 0031): mensagens pelo pedido; e-mails, Stripe, Wallet e PDF pela pessoa.</summary>
public sealed partial class LanguageTests(ApiFactory api) : IAsyncLifetime
{
    private const string Address = "kate@teste.local";
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin", IsActive = true });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static HttpClient Speaking(HttpClient client, string language)
    {
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);
        return client;
    }

    private Signup.Request SignupOf(string phone = "+353 85 123 4567") =>
        new("Kate Byrne", Address, phone, "DUB", false, "token");

    private async Task<User> SavedUser()
    {
        await using var db = api.CreateDbContext();
        return await db.Users.SingleAsync(u => u.Email == Address, Ct);
    }

    [Theory]
    [InlineData(null, "Informe um telefone válido")]
    [InlineData("fr-FR", "Informe um telefone válido")]
    [InlineData("pt-BR", "Informe um telefone válido")]
    [InlineData("en", "Enter a valid phone number")]
    [InlineData("en-IE", "Enter a valid phone number")]
    public async Task Validation_messages_follow_the_requested_language(string? language, string expected)
    {
        var browser = api.CreateBrowserClient();
        if (language is not null) Speaking(browser, language);

        var response = await browser.PostAsJsonAsync("/api/auth/signup", SignupOf("123"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        Assert.StartsWith(expected, (string)problem["errors"]!["phone"]![0]!);
    }

    [Fact]
    public async Task Signing_up_in_english_gets_an_english_email_and_an_english_account()
    {
        var browser = Speaking(api.CreateBrowserClient(), "en");

        var response = await browser.PostAsJsonAsync("/api/auth/signup", SignupOf(), Json.Options, Ct);

        var body = await response.Content.ReadFromJsonAsync<Signup.Response>(Json.Options, Ct);
        Assert.StartsWith("We've sent you an email", body!.Message);
        var email = Assert.Single(api.Email.Sent);
        Assert.Equal("Confirm your Galo Irlanda account", email.Subject);
        Assert.Contains("https://site.teste/en/sign-up/confirm?token=", email.Text);

        var token = TokenPattern().Match(email.Text).Groups[1].Value;
        var confirmed = await api.CreateBrowserClient()
            .PostAsJsonAsync("/api/auth/signup/confirm", new ConfirmSignup.Request(token), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        Assert.Equal("en", (await SavedUser()).Locale);
    }

    [Fact]
    public async Task Magic_link_follows_the_request_and_fills_an_account_without_a_language()
    {
        await api.SeedAsync(new User { Email = Address, DisplayName = "Kate" });
        var browser = Speaking(api.CreateBrowserClient(), "en");

        await browser.PostAsJsonAsync("/api/auth/magic-link", new RequestMagicLink.Request(Address), Ct);

        var email = Assert.Single(api.Email.Sent);
        Assert.Equal("Your Galo Irlanda sign-in link", email.Subject);
        Assert.Contains("https://site.teste/en/sign-in?token=", email.Text);

        await browser.PostAsJsonAsync("/api/auth/magic-link/consume",
            new ConsumeMagicLink.Request(TokenPattern().Match(email.Text).Groups[1].Value), Ct);

        Assert.Equal("en", (await SavedUser()).Locale);
    }

    [Fact]
    public async Task Joining_in_english_keeps_stripe_and_the_welcome_email_in_english()
    {
        var visitor = Speaking(await api.CreateClientAsAsync(role: null), "en");

        var response = await visitor.PostAsJsonAsync("/api/public/membership/checkout",
            new StartCheckout.Request("Kate Byrne", Address, "DUB", "+353 85 123 4567", null), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var checkout = Assert.Single(api.Stripe.Checkouts);
        Assert.Equal("en", checkout.Locale);
        Assert.Equal("https://site.teste/en/join/thanks", checkout.SuccessUrl);
        Assert.StartsWith("https://site.teste/en/join/details?", checkout.CancelUrl);
        Assert.Equal("en", checkout.Metadata[MembershipMetadata.Locale]);

        // O webhook não tem idioma nenhum no pedido: vale o que veio no checkout.
        var webhook = await api.CreateClient().SendAsync(StripeWebhooks.Request(
            StripeWebhooks.CheckoutCompleted("evt_en", Address, "Kate Byrne", "sub_en", locale: "en")), Ct);

        Assert.Equal(HttpStatusCode.OK, webhook.StatusCode);
        var welcome = Assert.Single(api.Email.Sent);
        Assert.StartsWith("Welcome to A Massa, member no.", welcome.Subject);
        Assert.Contains("https://site.teste/en/sign-in", welcome.Text);
        Assert.Equal("en", (await SavedUser()).Locale);
    }

    [Fact]
    public async Task Checkout_started_before_the_languages_still_welcomes_in_portuguese()
    {
        await api.CreateClient().SendAsync(StripeWebhooks.Request(
            StripeWebhooks.CheckoutCompleted("evt_pt", Address, "Kate Byrne", "sub_pt")), Ct);

        Assert.StartsWith("Bem-vindo à Massa", Assert.Single(api.Email.Sent).Subject);
        Assert.Null((await SavedUser()).Locale);
    }

    [Fact]
    public async Task Choosing_a_language_saves_it_and_rewrites_the_wallet_pass()
    {
        var (member, userId) = await api.CreateMemberClientAsync();

        var response = await member.PutAsJsonAsync("/api/account/locale", new SetAccountLocale.Request("en"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Equal("en", (await db.Users.SingleAsync(u => u.Id == userId, Ct)).Locale);
        var pass = Assert.Single(api.GoogleWallet.Patches).Pass;
        Assert.Equal("Member", (string?)pass["subheader"]!["defaultValue"]!["value"]);
        Assert.Equal("en", (string?)pass["subheader"]!["defaultValue"]!["language"]);
        Assert.EndsWith("/en/member", (string?)pass["linksModuleData"]!["uris"]![0]!["uri"]);
    }

    [Fact]
    public async Task Only_a_signed_in_person_chooses_and_only_between_the_two()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PutAsJsonAsync("/api/account/locale", new SetAccountLocale.Request("en"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await editor.PutAsJsonAsync("/api/account/locale", new SetAccountLocale.Request("fr"), Ct)).StatusCode);
    }

    [Fact]
    public async Task Billing_portal_and_card_pdf_follow_the_screen_being_read()
    {
        var (member, _) = await api.CreateMemberClientAsync();

        var pdf = await member.GetAsync("/api/member/card.pdf?ui-culture=en", Ct);
        Assert.StartsWith("galo-irlanda-member-card-", pdf.Content.Headers.ContentDisposition!.FileName);

        await Speaking(member, "en").PostAsync("/api/member/billing/portal", null, Ct);
        Assert.Equal(("https://site.teste/en/member", "en"), Assert.Single(api.Stripe.Portals));
    }

    [Fact]
    public async Task Invitation_goes_in_the_language_of_who_receives_it()
    {
        await api.SeedAsync(new User { Email = Address, DisplayName = "Kate", Locale = "en" });
        var admin = await api.CreateClientAsAsync(Roles.Admin);

        await admin.PostAsJsonAsync("/api/admin/users/invite", new InviteUser.Request(Address, "Kate", Roles.Editor), Ct);

        var email = Assert.Single(api.Email.Sent);
        Assert.Equal("You've been invited to the Galo Irlanda admin", email.Subject);
        Assert.Contains("https://site.teste/en/sign-in", email.Text);
    }

    [Theory]
    [InlineData("pt-BR", "Use três letras, como DUB.")]
    [InlineData("en", "Use three letters, like DUB.")]
    public async Task Admin_messages_follow_the_screen_too(string language, string expected)
    {
        var editor = Speaking(await api.CreateClientAsAsync(Roles.Editor), language);

        var response = await editor.PostAsJsonAsync("/api/admin/cities", new { code = "12", name = "Cidade" }, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        Assert.Contains(expected, problem["errors"]!["code"]!.AsArray().Select(m => (string?)m));
    }

    [GeneratedRegex(@"token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenPattern();
}
