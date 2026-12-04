using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.MemberArea;

/// <summary>Passe do Apple Wallet que se atualiza: os pedidos que o iPhone faz ao web service do PassKit (ADR 0037).</summary>
public sealed class AppleWalletUpdateTests(ApiFactory api) : IAsyncLifetime
{
    private const string Device = "aparelho-1";
    private const string PushToken = "a1b2c3d4";
    private const string PassType = ApiFactory.AppleWalletPassTypeId;

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Pass_tells_the_iphone_where_to_ask_for_updates()
    {
        var (member, userId) = await api.CreateMemberClientAsync();

        var pass = await DownloadAsync(member);

        Assert.Equal("https://api.teste/apple-wallet", (string?)pass["webServiceURL"]);
        Assert.True(((string)pass["authenticationToken"]!).Length >= 16);
        Assert.Equal(userId.ToString("N"), (string?)pass["serialNumber"]);
    }

    [Fact]
    public async Task Without_a_web_service_address_the_pass_stays_static()
    {
        await using var local = api.WithWebHostBuilder(b => b.UseSetting("AppleWallet:WebServiceUrl", ""));
        var (member, _) = await api.CreateMemberClientAsync();
        var client = local.CreateClient();
        foreach (var (name, value) in member.DefaultRequestHeaders) client.DefaultRequestHeaders.Add(name, value);

        var pass = await DownloadAsync(client);

        Assert.Null(pass["webServiceURL"]);
        Assert.Null(pass["authenticationToken"]);
    }

    [Fact]
    public async Task Device_registers_once_and_can_unregister()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);

        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(phone, userId, PushToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RegisterAsync(phone, userId, "outro9")).StatusCode);
        await using (var db = api.CreateDbContext())
            Assert.Equal("outro9", (await db.AppleWalletRegistrations.SingleAsync(Ct)).PushToken);

        Assert.Equal(HttpStatusCode.OK, (await phone.DeleteAsync(RegistrationUrl(userId), Ct)).StatusCode);
        await using (var db = api.CreateDbContext())
            Assert.False(await db.AppleWalletRegistrations.AnyAsync(Ct));
    }

    [Fact]
    public async Task Only_the_token_inside_the_pass_opens_it()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var (other, otherId) = await api.CreateMemberClientAsync(name: "Outro Sócio");
        var phone = await PhoneAsync(member);
        var anonymous = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await RegisterAsync(anonymous, userId, PushToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(PassUrl(userId), Ct)).StatusCode);
        // O token de um passe não serve para o passe de outra pessoa, nem um inventado.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RegisterAsync(phone, otherId, PushToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync(PassUrl(otherId), Ct)).StatusCode);
        anonymous.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "ApplePass inventado");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync(RegistrationUrl(userId), Ct)).StatusCode);
    }

    [Fact]
    public async Task Registration_needs_a_push_token()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);

        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(phone, userId, "")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(phone, userId, "../x")).StatusCode);
    }

    [Fact]
    public async Task A_new_name_reaches_the_saved_pass()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);
        await RegisterAsync(phone, userId, PushToken);
        var before = await ChangedAsync(since: null);
        using var first = await phone.GetAsync(PassUrl(userId), Ct);

        await RenameAsync(member, "Maria Atleticana");

        Assert.Equal([PushToken], api.ApplePush.Sent);
        var changed = await ChangedAsync(before!.LastUpdated);
        Assert.Equal([userId.ToString("N")], changed!.SerialNumbers);
        Assert.Null(await ChangedAsync(changed.LastUpdated));

        phone.DefaultRequestHeaders.IfModifiedSince = first.Content.Headers.LastModified;
        using var updated = await phone.GetAsync(PassUrl(userId), Ct);
        var pass = await PassAsync(updated);
        Assert.Equal("Maria Atleticana", (string?)pass["generic"]!["primaryFields"]![0]!["value"]);

        phone.DefaultRequestHeaders.IfModifiedSince = updated.Content.Headers.LastModified;
        Assert.Equal(HttpStatusCode.NotModified, (await phone.GetAsync(PassUrl(userId), Ct)).StatusCode);
    }

    [Fact]
    public async Task Two_changes_in_the_same_second_are_both_announced()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);
        await RegisterAsync(phone, userId, PushToken);
        var admin = await api.CreateClientAsAsync(Roles.Admin);

        await admin.PostAsync($"/api/admin/members/{userId}/reissue-card", null, Ct);
        var first = await ChangedAsync(since: null);
        await admin.PostAsync($"/api/admin/members/{userId}/reissue-card", null, Ct);

        Assert.Equal(2, api.ApplePush.Sent.Count);
        var second = await ChangedAsync(first!.LastUpdated);
        Assert.True(long.Parse(second!.LastUpdated, CultureInfo.InvariantCulture)
            > long.Parse(first.LastUpdated, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Dead_push_tokens_are_forgotten_and_apple_failures_do_not_break_the_change()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);
        await RegisterAsync(phone, userId, PushToken);

        api.ApplePush.Fail = true;
        await RenameAsync(member, "Nome Um");

        api.ApplePush.Fail = false;
        api.ApplePush.Gone.Add(PushToken);
        await RenameAsync(member, "Nome Dois");

        await using var db = api.CreateDbContext();
        Assert.False(await db.AppleWalletRegistrations.AnyAsync(Ct));
    }

    [Fact]
    public async Task Deleted_account_gets_a_voided_pass_and_the_registration_expires()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var phone = await PhoneAsync(member);
        await RegisterAsync(phone, userId, PushToken);
        string email;
        await using (var db = api.CreateDbContext())
        {
            await db.Subscriptions.Where(s => s.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "canceled"), Ct);
            email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).SingleAsync(Ct);
        }

        var deleted = await member.PostAsJsonAsync("/api/account/delete", new DeleteAccount.Request(email, false), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var response = await phone.GetAsync(PassUrl(userId), Ct);
        var pass = await PassAsync(response);
        Assert.True((bool?)pass["voided"]);
        Assert.Equal("Ex-sócio", (string?)pass["generic"]!["primaryFields"]![0]!["value"]);

        var cron = api.CreateClient();
        cron.DefaultRequestHeaders.Add("X-Internal-Secret", "segredo-de-teste");
        await cron.PostAsync("/internal/cron/tick", null, Ct);
        await using (var db = api.CreateDbContext())
        {
            Assert.True(await db.AppleWalletRegistrations.AnyAsync(Ct));
            var old = api.Clock.GetUtcNow().AddDays(-31);
            await db.AppleWalletRegistrations.ExecuteUpdateAsync(s => s.SetProperty(r => r.PassUpdatedAt, old), Ct);
        }

        await cron.PostAsync("/internal/cron/tick", null, Ct);

        await using var after = api.CreateDbContext();
        Assert.False(await after.AppleWalletRegistrations.AnyAsync(Ct));
    }

    [Fact]
    public async Task Wallet_can_report_errors()
    {
        var response = await api.CreateClient().PostAsJsonAsync(
            "/apple-wallet/v1/log", new { logs = new[] { "falhou" } }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static string RegistrationUrl(Guid userId) =>
        $"/apple-wallet/v1/devices/{Device}/registrations/{PassType}/{userId:N}";

    private static string PassUrl(Guid userId) => $"/apple-wallet/v1/passes/{PassType}/{userId:N}";

    private Task<HttpResponseMessage> RegisterAsync(HttpClient phone, Guid userId, string pushToken) =>
        phone.PostAsJsonAsync(RegistrationUrl(userId), new { pushToken }, Ct);

    private async Task<ListUpdatedApplePasses.Response?> ChangedAsync(string? since)
    {
        var query = since is null ? "" : $"?passesUpdatedSince={since}";
        using var response = await api.CreateClient()
            .GetAsync($"/apple-wallet/v1/devices/{Device}/registrations/{PassType}{query}", Ct);
        if (response.StatusCode == HttpStatusCode.NoContent) return null;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<ListUpdatedApplePasses.Response>(Json.Options, Ct);
    }

    /// <summary>O "iPhone": sem cookie nem header anti-CSRF, só o token que veio dentro do passe.</summary>
    private async Task<HttpClient> PhoneAsync(HttpClient member)
    {
        var token = (string)(await DownloadAsync(member))["authenticationToken"]!;
        var phone = api.CreateClient();
        phone.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"ApplePass {token}");
        return phone;
    }

    private async Task RenameAsync(HttpClient member, string name)
    {
        var me = await member.GetFromJsonAsync<GetAccount.Response>("/api/account", Json.Options, Ct);
        var response = await member.PutAsJsonAsync("/api/account",
            new UpdateAccount.Request("Maria", name, "+353871234567", "dub", false, true, me!.Version), Json.Options, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<JsonNode> DownloadAsync(HttpClient member)
    {
        using var response = await member.GetAsync("/api/member/card/apple-wallet", Ct);
        return await PassAsync(response);
    }

    private async Task<JsonNode> PassAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var stream = await response.Content.ReadAsStreamAsync(Ct);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        await using var json = await zip.GetEntry("pass.json")!.OpenAsync(Ct);
        return (await JsonNode.ParseAsync(json, cancellationToken: Ct))!;
    }
}
