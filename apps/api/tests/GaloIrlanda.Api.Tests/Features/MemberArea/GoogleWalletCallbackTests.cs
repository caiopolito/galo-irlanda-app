using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.MemberArea;

/// <summary>Avisos do Google quando o sócio salva ou remove a carteirinha (ADR 0019).</summary>
public sealed class GoogleWalletCallbackTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static string ObjectId(Guid userId) => $"{ApiFactory.GoogleWalletIssuer}.socio-{userId:N}";

    private Task<HttpResponseMessage> SendAsync(string body) =>
        api.CreateClient().SendAsync(GoogleWalletCallbacks.Request(body), Ct);

    private async Task<DateTimeOffset?> SavedAtAsync(Guid userId)
    {
        await using var db = api.CreateDbContext();
        return (await db.Members.SingleAsync(m => m.UserId == userId, Ct)).GoogleWalletSavedAt;
    }

    [Fact]
    public async Task Save_marks_the_card_as_in_the_wallet_and_delete_clears_it()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var now = api.Clock.GetUtcNow();

        var saved = await SendAsync(GoogleWalletCallbacks.Body("save", ObjectId(userId), now));

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(now, await SavedAtAsync(userId));
        var card = await member.GetFromJsonAsync<GetMemberCard.Response>("/api/member/card", Json.Options, Ct);
        Assert.True(card!.GoogleWalletSaved);

        var deleted = await SendAsync(GoogleWalletCallbacks.Body("del", ObjectId(userId), now));

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Null(await SavedAtAsync(userId));
        card = await member.GetFromJsonAsync<GetMemberCard.Response>("/api/member/card", Json.Options, Ct);
        Assert.False(card!.GoogleWalletSaved);
    }

    [Fact]
    public async Task Repeated_save_keeps_the_first_date()
    {
        var (_, userId) = await api.CreateMemberClientAsync();
        var first = api.Clock.GetUtcNow();
        await SendAsync(GoogleWalletCallbacks.Body("save", ObjectId(userId), first));

        api.Clock.Advance(TimeSpan.FromHours(1));
        var again = await SendAsync(GoogleWalletCallbacks.Body("save", ObjectId(userId), api.Clock.GetUtcNow()));

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(first, await SavedAtAsync(userId));
    }

    [Fact]
    public async Task Callback_signed_by_an_unknown_key_is_rejected()
    {
        var (_, userId) = await api.CreateMemberClientAsync();
        using var forger = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var response = await SendAsync(GoogleWalletCallbacks.Body("save", ObjectId(userId), api.Clock.GetUtcNow(), root: forger));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await SavedAtAsync(userId));
    }

    [Fact]
    public async Task Tampered_message_is_rejected()
    {
        var (_, userId) = await api.CreateMemberClientAsync();
        var (_, otherUserId) = await api.CreateMemberClientAsync(name: "Outro Sócio");
        var body = GoogleWalletCallbacks.Body("save", ObjectId(userId), api.Clock.GetUtcNow());

        // Troca o dono do passe dentro da mensagem já assinada.
        var response = await SendAsync(body.Replace(userId.ToString("N"), otherUserId.ToString("N")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await SavedAtAsync(otherUserId));
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("other-class")]
    [InlineData("other-issuer")]
    public async Task Expired_or_foreign_callbacks_are_rejected(string kind)
    {
        var (_, userId) = await api.CreateMemberClientAsync();
        var now = api.Clock.GetUtcNow();
        var body = kind switch
        {
            "expired" => GoogleWalletCallbacks.Body("save", ObjectId(userId), now, expiresAt: now.AddSeconds(-1)),
            "other-class" => GoogleWalletCallbacks.Body("save", ObjectId(userId), now, classId: $"{ApiFactory.GoogleWalletIssuer}.outra-classe"),
            _ => GoogleWalletCallbacks.Body("save", ObjectId(userId), now, issuer: "999999"),
        };

        var response = await SendAsync(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(await SavedAtAsync(userId));
    }

    [Fact]
    public async Task Callback_for_an_unknown_pass_is_acknowledged_and_ignored()
    {
        var response = await SendAsync(GoogleWalletCallbacks.Body("save", ObjectId(Guid.NewGuid()), api.Clock.GetUtcNow()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Setup_registers_the_callback_url_on_the_pass_class()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(InternalSecretFilter.HeaderName, "segredo-de-teste");

        var response = await client.PostAsync("/internal/google-wallet/setup", null, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (classId, passClass) = Assert.Single(api.GoogleWallet.Classes);
        Assert.Equal($"{ApiFactory.GoogleWalletIssuer}.socio-galo-irlanda", classId);
        Assert.Equal("https://api.teste/google-wallet/callback", (string?)passClass["callbackOptions"]!["url"]);
    }
}
