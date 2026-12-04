using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Features.Users;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Features.Users;

/// <summary>Depois do ADR 0030, o papel de sócio é só <c>member</c>.</summary>
public sealed class MemberRoleTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_old_role_name_can_no_longer_be_given()
    {
        var admin = await api.CreateClientAsAsync(Roles.Admin);
        var (_, userId) = await api.CreateClientWithUserAsync(Roles.Editor);

        var old = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/roles",
            new ChangeUserRoles.Request([Roles.Editor, "socio"]), Json.Options, Ct);
        var current = await admin.PutAsJsonAsync($"/api/admin/users/{userId}/roles",
            new ChangeUserRoles.Request([Roles.Editor, Roles.Member]), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, current.StatusCode);
    }
}
