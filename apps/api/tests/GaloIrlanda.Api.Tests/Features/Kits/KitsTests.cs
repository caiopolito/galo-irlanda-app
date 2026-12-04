using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Kits;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Kits;

public sealed class KitsTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<KitOrder> SeedOrderAsync(string name = "Maria da Silva")
    {
        var (_, userId) = await api.CreateMemberClientAsync(name: name);
        return await api.SeedAsync(new KitOrder
        {
            UserId = userId, StripeCheckoutSessionId = $"cs_{userId:N}", PurchasedAt = api.Clock.GetUtcNow(),
        });
    }

    private async Task<PagedResponse<ListKitOrders.Item>> ListAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PagedResponse<ListKitOrders.Item>>($"/api/admin/kits{query}", Json.Options, Ct))!;

    private Task<HttpResponseMessage> DeliverAsync(HttpClient client, Guid id, bool delivered, uint version) =>
        client.PutAsJsonAsync($"/api/admin/kits/{id}/delivery",
            new SetKitDelivery.Request(delivered, version), Json.Options, Ct);

    [Fact]
    public async Task Editor_marks_a_kit_as_delivered_and_can_undo_it()
    {
        var order = await SeedOrderAsync();
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var pending = Assert.Single((await ListAsync(editor, "?delivered=false")).Items);
        Assert.Equal("Maria da Silva", pending.FullName);

        var response = await DeliverAsync(editor, order.Id, delivered: true, pending.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await ListAsync(editor, "?delivered=false")).Items);
        var delivered = Assert.Single((await ListAsync(editor, "?delivered=true")).Items);
        Assert.Equal(api.Clock.GetUtcNow(), delivered.DeliveredAt);
        Assert.Equal($"Teste {Roles.Editor}", delivered.DeliveredByName);

        await DeliverAsync(editor, order.Id, delivered: false, delivered.Version);

        Assert.Null(Assert.Single((await ListAsync(editor)).Items).DeliveredAt);
        await using var db = api.CreateDbContext();
        Assert.Equal(2, await db.AuditEntries.CountAsync(a => a.EntityType == "kit_order" && a.Action == "update", Ct));
    }

    [Fact]
    public async Task Pending_kits_come_first_and_search_finds_the_member()
    {
        var first = await SeedOrderAsync("Ana Souza");
        await SeedOrderAsync("Bia Lima");
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var ana = (await ListAsync(editor, "?search=ana")).Items.Single();
        await DeliverAsync(editor, first.Id, delivered: true, ana.Version);

        var all = await ListAsync(editor);

        Assert.Equal(["Bia Lima", "Ana Souza"], all.Items.Select(i => i.FullName));
    }

    [Fact]
    public async Task Stale_version_is_rejected()
    {
        var order = await SeedOrderAsync();
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var version = (await ListAsync(editor)).Items.Single().Version;
        await DeliverAsync(editor, order.Id, delivered: true, version);

        var response = await DeliverAsync(editor, order.Id, delivered: false, version);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_kit_is_not_found()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var response = await DeliverAsync(editor, Guid.CreateVersion7(), delivered: true, version: 0);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(Roles.Member, HttpStatusCode.Forbidden)]
    public async Task Only_the_admin_team_sees_the_kits(string? role, HttpStatusCode expected)
    {
        var client = await api.CreateClientAsAsync(role);

        Assert.Equal(expected, (await client.GetAsync("/api/admin/kits", Ct)).StatusCode);
        Assert.Equal(expected, (await DeliverAsync(client, Guid.CreateVersion7(), true, 0)).StatusCode);
    }
}
