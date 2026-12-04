using System.Globalization;
using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Depois do aviso, o iPhone pergunta quais dos passes dele mudaram. Sem token (é o protocolo): quem protege é o
/// identificador do aparelho, e a resposta só traz números de série.
/// </summary>
public static class ListUpdatedApplePasses
{
    public sealed record Response(IReadOnlyList<string> SerialNumbers, string LastUpdated);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet(ApplePassWebService.Prefix + "/devices/{deviceId}/registrations/{passTypeId}", Handle)
            .WithName(nameof(ListUpdatedApplePasses)).ExcludeFromDescription().AllowAnonymous();

    private static async Task<Results<Ok<Response>, NoContent, NotFound>> Handle(
        string deviceId, string passTypeId, string? passesUpdatedSince,
        AppleWalletPass pass, AppDbContext db, CancellationToken ct)
    {
        if (passTypeId != pass.PassTypeId) return TypedResults.NotFound();

        var query = db.AppleWalletRegistrations.Where(r => r.DeviceId == deviceId);
        if (long.TryParse(passesUpdatedSince, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            var since = DateTimeOffset.FromUnixTimeSeconds(seconds);
            query = query.Where(r => r.PassUpdatedAt > since);
        }

        var changed = await query.Select(r => new { r.UserId, r.PassUpdatedAt }).ToListAsync(ct);
        if (changed.Count == 0) return TypedResults.NoContent();

        return TypedResults.Ok(new Response(
            changed.Select(r => r.UserId.ToString("N")).ToList(),
            changed.Max(r => r.PassUpdatedAt).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)));
    }
}
