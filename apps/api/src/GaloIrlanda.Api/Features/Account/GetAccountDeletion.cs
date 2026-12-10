using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>Antes de excluir: o que impede e o que a pessoa perde.</summary>
public static class GetAccountDeletion
{
    public sealed record Response(string? Blocker, bool LosesPaidTime, bool PendingKit, bool AppleStillBilling);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/deletion", Handle).WithName(nameof(GetAccountDeletion)).WithSummary("Avisos antes de excluir a conta");

    private static async Task<Ok<Response>> Handle(
        CurrentUser currentUser, AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var check = await AccountDeletionCheck.ForAsync(db, currentUser.Id!.Value, clock.GetUtcNow(), ct);
        return TypedResults.Ok(new Response(check.Blocker, check.LosesPaidTime, check.PendingKit, check.AppleStillBilling));
    }
}
