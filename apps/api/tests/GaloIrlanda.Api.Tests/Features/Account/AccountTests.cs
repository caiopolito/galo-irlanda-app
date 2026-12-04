using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GaloIrlanda.Api.Tests.Features.Account;

/// <summary>Perfil da conta, consentimento para novidades e exclusão (ADR 0026 e 0028).</summary>
public sealed class AccountTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
        await api.SeedAsync(new SiteSettings());
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Conta gratuita: usuário sem papel nenhum.</summary>
    private async Task<(HttpClient Client, Guid UserId, string Email)> CreateAccountAsync()
    {
        var user = new User { Email = $"{Guid.NewGuid():N}@teste.local", DisplayName = "Zé", Phone = "+353 85 000 0000" };
        await api.SeedAsync(user);
        var client = await api.CreateClientAsAsync(role: null);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HeaderName, $"{user.Id}:nenhum");
        return (client, user.Id, user.Email);
    }

    private static async Task<GetAccount.Response> ProfileAsync(HttpClient client, CancellationToken ct) =>
        (await client.GetFromJsonAsync<GetAccount.Response>("/api/account", Json.Options, ct))!;

    private Task<HttpResponseMessage> Save(HttpClient client, GetAccount.Response me, bool newsletter,
        string phone = "+353 85 123 4567", bool? tags = null, string name = "José da Silva") =>
        client.PutAsJsonAsync("/api/account",
            new UpdateAccount.Request("Zé", name, phone, "dub", newsletter, tags, me.Version), Json.Options, Ct);

    private Task<HttpResponseMessage> Delete(HttpClient client, string email, bool keep) =>
        client.PostAsJsonAsync("/api/account/delete", new DeleteAccount.Request(email, keep), Json.Options, Ct);

    [Fact]
    public async Task Account_without_membership_edits_its_profile()
    {
        var (client, userId, _) = await CreateAccountAsync();

        var response = await Save(client, await ProfileAsync(client, Ct), newsletter: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await ProfileAsync(client, Ct);
        Assert.Equal(("José da Silva", "+353851234567", "DUB", true), (me.FullName, me.Phone, me.CityCode, me.Newsletter));
        Assert.Null(me.MemberNumber);
        await using var db = api.CreateDbContext();
        Assert.Equal(api.Clock.GetUtcNow(), (await db.Users.SingleAsync(u => u.Id == userId, Ct)).NewsletterConsentedAt);
    }

    [Fact]
    public async Task Member_profile_changes_reach_the_member_record_and_the_wallet_pass()
    {
        var (client, userId) = await api.CreateMemberClientAsync();

        await Save(client, await ProfileAsync(client, Ct), newsletter: false, tags: false, name: "Maria de Souza");

        await using var db = api.CreateDbContext();
        var member = await db.Members.SingleAsync(m => m.UserId == userId, Ct);
        Assert.Equal(("Maria de Souza", "+353851234567", false), (member.FullName, member.Phone, member.PhotoTagOptIn));
        Assert.Single(api.GoogleWallet.Patches);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("ligue pra mim 1234567")]
    [InlineData("085 123 4567")] // sem o código do país
    [InlineData("+353 85 12")] // curto para a Irlanda
    [InlineData("+353 85 123 456 789 012")] // longo para a Irlanda
    public async Task Phone_is_required_and_checked(string phone)
    {
        var (client, _, _) = await CreateAccountAsync();

        var response = await Save(client, await ProfileAsync(client, Ct), newsletter: false, phone);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.Contains("phone", problem!.Errors.Keys);
    }

    [Theory]
    [InlineData("+55 (31) 99999-8888", "+5531999998888")]
    [InlineData("+44 7400 123456", "+447400123456")]
    [InlineData("+353851234567", "+353851234567")]
    public async Task Phones_from_other_countries_are_stored_in_international_format(string typed, string stored)
    {
        var (client, userId, _) = await CreateAccountAsync();

        Assert.Equal(HttpStatusCode.OK, (await Save(client, await ProfileAsync(client, Ct), newsletter: false, typed)).StatusCode);

        await using var db = api.CreateDbContext();
        Assert.Equal(stored, (await db.Users.SingleAsync(u => u.Id == userId, Ct)).Phone);
    }

    [Fact]
    public async Task Anonymous_visitors_have_no_account_endpoints()
    {
        var anonymous = await api.CreateClientAsAsync(role: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/account", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Delete(anonymous, "a@teste.local", false)).StatusCode);
    }

    [Fact]
    public async Task Deleting_anonymises_everything_personal()
    {
        var (client, userId, email) = await CreateAccountAsync();
        await Save(client, await ProfileAsync(client, Ct), newsletter: true);

        Assert.Equal(HttpStatusCode.NoContent, (await Delete(client, email.ToUpperInvariant(), keep: false)).StatusCode);

        await using var db = api.CreateDbContext();
        var user = await db.Users.Include(u => u.Roles).SingleAsync(u => u.Id == userId, Ct);
        Assert.Equal(UserStatus.Erased, user.Status);
        Assert.Equal($"erased+{userId:N}@invalid", user.Email);
        Assert.Equal("Ex-sócio", user.DisplayName);
        Assert.Null(user.FullName);
        Assert.Null(user.Phone);
        Assert.Null(user.CityCode);
        Assert.Null(user.NewsletterConsentedAt);
        Assert.False(await db.NewsletterSubscribers.AnyAsync(Ct));
        var audit = await db.AuditEntries.Where(a => a.EntityId == userId.ToString()).ToListAsync(Ct);
        Assert.Contains(audit, a => a.Action == "erase");
        Assert.All(audit, a => Assert.Null(a.Changes));
    }

    [Fact]
    public async Task Wrong_confirmation_email_deletes_nothing()
    {
        var (client, userId, _) = await CreateAccountAsync();

        var response = await Delete(client, "outro@teste.local", keep: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Equal(UserStatus.Active, (await db.Users.SingleAsync(u => u.Id == userId, Ct)).Status);
    }

    [Fact]
    public async Task Keeping_the_newsletter_leaves_only_name_email_and_consent()
    {
        var (client, _, email) = await CreateAccountAsync();
        await Save(client, await ProfileAsync(client, Ct), newsletter: false);

        await Delete(client, email, keep: true);

        await using var db = api.CreateDbContext();
        var contact = await db.NewsletterSubscribers.SingleAsync(Ct);
        Assert.Equal((email, "José da Silva", api.Clock.GetUtcNow()), (contact.Email, contact.Name, contact.ConsentedAt));
    }

    [Fact]
    public async Task Active_subscription_blocks_deletion()
    {
        var (client, userId) = await api.CreateMemberClientAsync();
        var email = (await ProfileAsync(client, Ct)).Email;

        var check = await client.GetFromJsonAsync<GetAccountDeletion.Response>("/api/account/deletion", Json.Options, Ct);
        var response = await Delete(client, email, keep: false);

        Assert.NotNull(check!.Blocker);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Equal(UserStatus.Active, (await db.Users.SingleAsync(u => u.Id == userId, Ct)).Status);
    }

    [Fact]
    public async Task Member_with_cancellation_scheduled_can_delete_and_the_card_dies()
    {
        var (client, userId) = await api.CreateMemberClientAsync();
        await using (var db = api.CreateDbContext())
        {
            (await db.Subscriptions.SingleAsync(Ct)).CancelAtPeriodEnd = true;
            await db.SaveChangesAsync(Ct);
        }
        await api.SeedAsync(new KitOrder { UserId = userId, StripeCheckoutSessionId = "cs_1", PurchasedAt = api.Clock.GetUtcNow() });
        var email = (await ProfileAsync(client, Ct)).Email;

        var check = await client.GetFromJsonAsync<GetAccountDeletion.Response>("/api/account/deletion", Json.Options, Ct);
        var response = await Delete(client, email, keep: false);

        Assert.Equal((null, true, true), (check!.Blocker, check.LosesPaidTime, check.PendingKit));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var after = api.CreateDbContext();
        var member = await after.Members.SingleAsync(Ct);
        Assert.Equal(("Ex-sócio", null, null, (short)2), (member.FullName, member.Phone, member.CityCode, member.CardKeyVersion));
        Assert.Single(await after.KitOrders.ToListAsync(Ct));
        Assert.Equal("EXPIRED", (string?)Assert.Single(api.GoogleWallet.Patches).Pass["state"]);
    }

    [Fact]
    public async Task The_only_admin_cannot_delete_the_account()
    {
        var (admin, _) = await api.CreateClientWithUserAsync(Roles.Admin);
        var email = (await ProfileAsync(admin, Ct)).Email;

        Assert.Equal(HttpStatusCode.BadRequest, (await Delete(admin, email, keep: false)).StatusCode);

        await api.CreateClientAsAsync(Roles.Admin);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(admin, email, keep: false)).StatusCode);
    }

    [Fact]
    public async Task Unsubscribe_link_works_without_signing_in()
    {
        var (client, userId, email) = await CreateAccountAsync();
        await Save(client, await ProfileAsync(client, Ct), newsletter: true);
        await api.SeedAsync(new NewsletterSubscriber { Email = "fora@teste.local", Name = "Fora", ConsentedAt = api.Clock.GetUtcNow() });
        var links = api.Services.GetRequiredService<NewsletterLinks>();
        var anonymous = await api.CreateClientAsAsync(role: null);

        foreach (var address in new[] { email, "fora@teste.local" })
        {
            var response = await anonymous.PostAsJsonAsync("/api/public/newsletter/unsubscribe",
                new Unsubscribe.Request(links.Token(address)), Json.Options, Ct);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }
        var forged = await anonymous.PostAsJsonAsync("/api/public/newsletter/unsubscribe",
            new Unsubscribe.Request("inventado"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Null((await db.Users.SingleAsync(u => u.Id == userId, Ct)).NewsletterConsentedAt);
        Assert.False(await db.NewsletterSubscribers.AnyAsync(Ct));
    }

    [Fact]
    public async Task Admin_exports_only_who_consented_with_formulas_defused()
    {
        await CreateAccountAsync(); // sem consentimento
        var (client, _, email) = await CreateAccountAsync();
        await Save(client, await ProfileAsync(client, Ct), newsletter: true, name: "=1+1");
        await api.SeedAsync(new NewsletterSubscriber { Email = "fora@teste.local", Name = "Fora \"da\" Silva", ConsentedAt = api.Clock.GetUtcNow() });
        var admin = await api.CreateClientAsAsync(Roles.Admin);

        var csv = await admin.GetStringAsync("/api/admin/newsletter/export", Ct);

        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.Contains($"\"{email}\",\"'=1+1\"", csv);
        Assert.Contains("\"Fora \"\"da\"\" Silva\"", csv);
        Assert.Contains("https://site.teste/unsubscribe?token=", csv);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(Roles.Editor, HttpStatusCode.Forbidden)]
    public async Task Only_admins_export_the_list(string? role, HttpStatusCode expected)
    {
        var client = await api.CreateClientAsAsync(role);

        Assert.Equal(expected, (await client.GetAsync("/api/admin/newsletter/export", Ct)).StatusCode);
    }

    [Fact]
    public async Task Paying_again_brings_the_consent_back_to_the_new_account()
    {
        await api.SeedAsync(new NewsletterSubscriber { Email = "volta@teste.local", Name = "Volta", ConsentedAt = api.Clock.GetUtcNow() });

        await api.CreateClient().SendAsync(
            StripeWebhooks.Request(StripeWebhooks.CheckoutCompleted("evt_1", "volta@teste.local", "Volta da Silva", "sub_1")), Ct);

        await using var db = api.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Email == "volta@teste.local", Ct);
        Assert.Equal(api.Clock.GetUtcNow(), user.NewsletterConsentedAt);
        Assert.Equal(("Volta da Silva", "DUB"), (user.FullName, user.CityCode));
        Assert.False(await db.NewsletterSubscribers.AnyAsync(Ct));
    }
}
