using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>O iPhone pede para ser avisado das mudanças de um passe que acabou de salvar.</summary>
public static class RegisterApplePassDevice
{
    public const string Route = ApplePassWebService.Prefix + "/devices/{deviceId}/registrations/{passTypeId}/{serialNumber}";

    public sealed record Request(string? PushToken);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost(Route, Handle).WithName(nameof(RegisterApplePassDevice)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<Ok, Created, BadRequest, UnauthorizedHttpResult>> Handle(
        string deviceId, string passTypeId, string serialNumber, Request body, HttpRequest request,
        AppleWalletPass pass, AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (ApplePassWebService.Authorize(request, pass, passTypeId, serialNumber) is not { } userId)
            return TypedResults.Unauthorized();
        if (deviceId.Length > 200 || body.PushToken is not { Length: > 0 and <= 200 } token || !token.All(char.IsAsciiLetterOrDigit))
            return TypedResults.BadRequest();
        if (!await db.Members.AnyAsync(m => m.UserId == userId, ct)) return TypedResults.Unauthorized();

        var registrations = await db.AppleWalletRegistrations.Where(r => r.UserId == userId).ToListAsync(ct);
        if (registrations.FirstOrDefault(r => r.DeviceId == deviceId) is { } existing)
        {
            existing.PushToken = token;
            await db.SaveChangesAsync(ct);
            return TypedResults.Ok();
        }

        var now = AppleWalletUpdates.Now(clock);
        db.AppleWalletRegistrations.Add(new AppleWalletRegistration
        {
            DeviceId = deviceId,
            UserId = userId,
            PushToken = token,
            CreatedAt = now,
            PassUpdatedAt = registrations.Count > 0 ? registrations.Max(r => r.PassUpdatedAt) : now,
        });
        await db.SaveChangesAsync(ct);
        return TypedResults.Created();
    }
}
