using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>A pessoa removeu o passe do Wallet (ou desligou as atualizações): o registro do aparelho some.</summary>
public static class UnregisterApplePassDevice
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapDelete(RegisterApplePassDevice.Route, Handle)
            .WithName(nameof(UnregisterApplePassDevice)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<Ok, UnauthorizedHttpResult>> Handle(
        string deviceId, string passTypeId, string serialNumber, HttpRequest request,
        AppleWalletPass pass, AppDbContext db, CancellationToken ct)
    {
        if (ApplePassWebService.Authorize(request, pass, passTypeId, serialNumber) is not { } userId)
            return TypedResults.Unauthorized();

        await db.AppleWalletRegistrations
            .Where(r => r.UserId == userId && r.DeviceId == deviceId)
            .ExecuteDeleteAsync(ct);
        return TypedResults.Ok();
    }
}
