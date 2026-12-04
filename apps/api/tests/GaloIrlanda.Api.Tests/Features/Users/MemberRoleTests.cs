using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Users;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Users;

/// <summary>Papel <c>socio</c> → <c>member</c> (ADR 0030): enquanto dura a etapa de expandir, os dois valem.</summary>
public sealed class MemberRoleTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>Sócio gravado antes da troca de nome.</summary>
    private async Task<(HttpClient Client, Guid UserId)> LegacyMember()
    {
        var (client, userId) = await api.CreateMemberClientAsync();
        await using var db = api.CreateDbContext();
        await db.UserRoles.Where(r => r.UserId == userId).ExecuteDeleteAsync(Ct);
        db.UserRoles.Add(new UserRole { UserId = userId, Role = Roles.LegacyMember });
        await db.SaveChangesAsync(Ct);
        client.DefaultRequestHeaders.Remove(TestAuthHandler.HeaderName);
        client.DefaultRequestHeaders.Add(TestAuthHandler.HeaderName, $"{userId}:{Roles.LegacyMember}");
        return (client, userId);
    }

    [Fact]
    public async Task Member_area_accepts_the_old_and_the_new_role()
    {
        var (current, _) = await api.CreateMemberClientAsync();
        var (legacy, _) = await LegacyMember();
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        Assert.Equal(HttpStatusCode.OK, (await current.GetAsync("/api/member/me", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await legacy.GetAsync("/api/member/me", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync("/api/member/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Admin_can_change_other_roles_of_someone_who_still_has_the_old_one()
    {
        var (_, userId) = await LegacyMember();
        var admin = await api.CreateClientAsAsync(Roles.Admin);

        var response = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/roles",
            new ChangeUserRoles.Request([Roles.LegacyMember, Roles.Editor]), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var db = api.CreateDbContext();
        Assert.Equal([Roles.Editor, Roles.LegacyMember],
            await db.UserRoles.Where(r => r.UserId == userId).Select(r => r.Role).OrderBy(r => r).ToListAsync(Ct));
    }

    [Fact]
    public async Task Paying_again_does_not_give_a_second_member_role()
    {
        var (_, userId) = await LegacyMember();
        string email;
        await using (var db = api.CreateDbContext())
        {
            email = (await db.Users.SingleAsync(u => u.Id == userId, Ct)).Email;
        }

        var paid = StripeWebhooks.CheckoutCompleted("evt_back", email, "Maria da Silva", "sub_back");
        var response = await api.CreateClient().SendAsync(StripeWebhooks.Request(paid, StripeWebhooks.Secret), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var after = api.CreateDbContext();
        Assert.Equal(Roles.LegacyMember, (await after.UserRoles.SingleAsync(r => r.UserId == userId, Ct)).Role);
    }
}
