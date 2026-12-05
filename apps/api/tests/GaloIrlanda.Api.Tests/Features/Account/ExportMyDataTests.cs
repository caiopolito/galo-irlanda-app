using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Account;

/// <summary>"Baixar meus dados": tudo da própria pessoa, nada de segredo nem de outra.</summary>
public sealed class ExportMyDataTests(ApiFactory api) : IAsyncLifetime
{
    private const string Url = "/api/account/export";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Member_downloads_their_own_data_without_secrets_or_other_people()
    {
        var (member, userId) = await api.CreateMemberClientAsync(name: "Maria Exportada");
        var (_, otherId) = await api.CreateMemberClientAsync(name: "Outra Pessoa");
        var open = NewPoll("Camisa nova", secret: false);
        var secret = NewPoll("Voto secreto", secret: true);
        await api.SeedAsync(open);
        await api.SeedAsync(secret);
        await using (var db = api.CreateDbContext())
        {
            db.ExternalLogins.Add(new ExternalLogin { Provider = "google", Subject = "g-123", UserId = userId, CreatedAt = api.Clock.GetUtcNow() });
            db.AppleWalletRegistrations.Add(new AppleWalletRegistration { DeviceId = "aparelho-secreto", UserId = userId, PushToken = "token-secreto" });
            foreach (var (poll, who) in new[] { (open, userId), (secret, userId), (open, otherId) })
            {
                db.Set<PollParticipation>().Add(new PollParticipation { PollId = poll.Id, UserId = who, VotedAt = api.Clock.GetUtcNow() });
                db.Set<PollBallot>().Add(new PollBallot { PollId = poll.Id, OptionId = poll.Options[0].Id, UserId = poll.IsSecret ? null : who });
            }
            await db.SaveChangesAsync(Ct);
        }

        using var response = await member.GetAsync(Url, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ExportMyData.FileName, response.Content.Headers.ContentDisposition?.FileName);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        var text = await response.Content.ReadAsStringAsync(Ct);
        var data = JsonNode.Parse(text)!;
        Assert.Equal("Maria Exportada", (string?)data["membership"]!["fullName"]);
        Assert.Equal(1, (int?)data["membership"]!["appleWalletDevices"]);
        Assert.Equal("g-123", (string?)data["signInAccounts"]![0]!["providerId"]);
        Assert.Equal("active", (string?)data["subscriptions"]![0]!["status"]);
        var votes = data["votes"]!.AsArray();
        Assert.Equal(2, votes.Count);
        Assert.Equal("Sim", (string?)votes.Single(v => (string?)v!["poll"] == "Camisa nova")!["choice"]);
        Assert.Null(votes.Single(v => (string?)v!["poll"] == "Voto secreto")!["choice"]);
        Assert.DoesNotContain("Outra Pessoa", text);
        Assert.DoesNotContain(otherId.ToString(), text);
        Assert.DoesNotContain("aparelho-secreto", text);
        Assert.DoesNotContain("token-secreto", text);
        Assert.DoesNotContain("tokenHash", text);
    }

    [Fact]
    public async Task Account_without_membership_can_download_too()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var data = await editor.GetFromJsonAsync<JsonNode>(Url, Ct);

        Assert.Null(data!["membership"]);
        Assert.Equal("editor", (string?)data["profile"]!["roles"]![0]);
        Assert.Empty(data["votes"]!.AsArray());
    }

    [Fact]
    public async Task Needs_a_session()
    {
        var anonymous = await api.CreateClientAsAsync(null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url, Ct)).StatusCode);
    }

    private Poll NewPoll(string title, bool secret)
    {
        var poll = new Poll
        {
            Title = title, IsSecret = secret, IsPublished = true,
            OpensAt = api.Clock.GetUtcNow().AddDays(-1), ClosesAt = api.Clock.GetUtcNow().AddDays(1),
        };
        poll.Options.Add(new PollOption { PollId = poll.Id, Label = "Sim" });
        poll.Options.Add(new PollOption { PollId = poll.Id, Label = "Não", SortOrder = 1 });
        return poll;
    }
}
