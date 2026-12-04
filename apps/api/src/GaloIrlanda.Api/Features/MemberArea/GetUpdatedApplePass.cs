using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>O iPhone baixa a versão atual de um passe salvo. Sem mudança desde a última vez, responde 304.</summary>
public static class GetUpdatedApplePass
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet(ApplePassWebService.Prefix + "/passes/{passTypeId}/{serialNumber}", Handle)
            .WithName(nameof(GetUpdatedApplePass)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<FileContentHttpResult, StatusCodeHttpResult, UnauthorizedHttpResult>> Handle(
        string passTypeId, string serialNumber, HttpContext http,
        AppleWalletPass pass, AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (ApplePassWebService.Authorize(http.Request, pass, passTypeId, serialNumber) is not { } userId)
            return TypedResults.Unauthorized();
        if (!pass.IsEnabled) return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.Unauthorized();

        var modified = await db.AppleWalletRegistrations.Where(r => r.UserId == userId)
            .MaxAsync(r => (DateTimeOffset?)r.PassUpdatedAt, ct) ?? AppleWalletUpdates.Now(clock);
        if (http.Request.GetTypedHeaders().IfModifiedSince is { } known && known >= modified)
            return TypedResults.StatusCode(StatusCodes.Status304NotModified);

        // Conta excluída: o passe vai anulado, mesmo que a assinatura ainda esteja correndo (como no Google).
        var user = await db.Users.Where(u => u.Id == userId).Select(u => new { u.Status, u.Locale }).SingleAsync(ct);
        var state = user.Status == UserStatus.Erased
            ? MembershipState.None
            : await MemberStatus.StateAsync(db, userId, ct);

        http.Response.Headers[HeaderNames.CacheControl] = "no-store";
        return TypedResults.File(
            pass.Build(member, state, user.Locale ?? Languages.Current), AppleWalletPass.ContentType,
            lastModified: modified);
    }
}
