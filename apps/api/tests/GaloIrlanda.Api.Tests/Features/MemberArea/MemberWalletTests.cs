using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Integrations.GoogleWallet;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.MemberArea;

/// <summary>Carteirinha no Google Wallet: link assinado e passe atualizado quando o sócio muda.</summary>
public sealed class MemberWalletTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Member_gets_a_signed_save_link_with_the_card_qr()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var card = await member.GetFromJsonAsync<GetMemberCard.Response>("/api/socio/card", Json.Options, Ct);
        Assert.True(card!.GoogleWallet);

        var link = await member.GetFromJsonAsync<GetGoogleWalletLink.Response>("/api/socio/card/google-wallet", Json.Options, Ct);

        Assert.StartsWith(GoogleWalletSigner.SaveUrlPrefix, link!.Url);
        var claims = VerifiedClaims(link.Url[GoogleWalletSigner.SaveUrlPrefix.Length..]);
        Assert.Equal("savetowallet", (string?)claims["typ"]);
        Assert.Equal(ApiFactory.GoogleWalletEmail, (string?)claims["iss"]);
        Assert.Equal($"{ApiFactory.GoogleWalletIssuer}.socio-galo-irlanda", (string?)claims["payload"]!["genericClasses"]![0]!["id"]);

        var pass = claims["payload"]!["genericObjects"]![0]!;
        Assert.Equal($"{ApiFactory.GoogleWalletIssuer}.socio-{userId:N}", (string?)pass["id"]);
        Assert.Equal("Maria da Silva", (string?)pass["header"]!["defaultValue"]!["value"]);
        Assert.Equal("ACTIVE", (string?)pass["state"]);
        Assert.Equal("Em dia", ModuleBody(pass, "mensalidade"));
        Assert.Equal("Mensal", ModuleBody(pass, "tarifa"));
        Assert.True(await IsValidCardAsync((string)pass["barcode"]!["value"]!));
    }

    [Fact]
    public async Task Only_members_get_a_wallet_link()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/socio/card/google-wallet", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync("/api/socio/card/google-wallet", Ct)).StatusCode);
    }

    [Fact]
    public async Task Reissuing_the_card_puts_the_new_qr_in_the_wallet_pass()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var oldCard = await member.GetFromJsonAsync<GetMemberCard.Response>("/api/socio/card", Json.Options, Ct);
        var admin = await api.CreateClientAsAsync(Roles.Admin);

        var response = await admin.PostAsync($"/api/admin/members/{userId}/reissue-card", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var (objectId, pass) = Assert.Single(api.GoogleWallet.Patches);
        Assert.Equal($"{ApiFactory.GoogleWalletIssuer}.socio-{userId:N}", objectId);
        Assert.True(await IsValidCardAsync((string)pass["barcode"]!["value"]!));
        Assert.False(await IsValidCardAsync(oldCard!.VerificationUrl));
    }

    [Fact]
    public async Task Payment_changes_from_stripe_update_the_wallet_pass()
    {
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
        await SendAsync(StripeWebhooks.CheckoutCompleted("evt_1", "maria@teste.local", "Maria", "sub_1"));
        api.GoogleWallet.Patches.Clear();

        await SendAsync(StripeWebhooks.SubscriptionUpdated("evt_2", "sub_1", "past_due", created: 1_793_000_100));
        var pending = api.GoogleWallet.Patches.Single().Pass;
        Assert.Equal("ACTIVE", (string?)pending["state"]);
        Assert.Equal("Pendente", ModuleBody(pending, "mensalidade"));

        await SendAsync(StripeWebhooks.SubscriptionUpdated("evt_3", "sub_1", "canceled", created: 1_793_000_200));
        var ended = api.GoogleWallet.Patches.Last().Pass;
        Assert.Equal("EXPIRED", (string?)ended["state"]);
        Assert.Equal("Encerrada", ModuleBody(ended, "mensalidade"));
    }

    [Fact]
    public async Task Google_outage_does_not_break_the_reissue()
    {
        var (_, userId) = await api.CreateMemberClientAsync();
        var admin = await api.CreateClientAsAsync(Roles.Admin);
        api.GoogleWallet.Fail = true;

        var response = await admin.PostAsync($"/api/admin/members/{userId}/reissue-card", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Equal(2, (await db.Members.SingleAsync(m => m.UserId == userId, Ct)).CardKeyVersion);
    }

    private async Task SendAsync(object stripeEvent)
    {
        var response = await api.CreateClient().SendAsync(StripeWebhooks.Request(stripeEvent), Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<bool> IsValidCardAsync(string verificationUrl)
    {
        var token = verificationUrl.Split("/carteirinha/")[1];
        var check = await api.CreateClient().GetFromJsonAsync<VerifyMemberCard.Response>($"/api/public/card/{token}", Json.Options, Ct);
        return check!.Valid;
    }

    private static string? ModuleBody(JsonNode pass, string id) =>
        (string?)pass["textModulesData"]!.AsArray().Single(m => (string?)m!["id"] == id)!["body"];

    /// <summary>Confere a assinatura RS256 com a chave pública de teste e devolve as claims.</summary>
    private static JsonObject VerifiedClaims(string jwt)
    {
        var parts = jwt.Split('.');
        Assert.Equal(3, parts.Length);
        Assert.True(ApiFactory.GoogleWalletKey.VerifyData(
            Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), Base64Url.DecodeFromChars(parts[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        return JsonNode.Parse(Base64Url.DecodeFromChars(parts[1]))!.AsObject();
    }
}
