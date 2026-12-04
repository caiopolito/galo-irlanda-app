using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>Link de convite do grupo, só para quem tem conta (ADR 0027).</summary>
public static class GetWhatsappGroup
{
    public sealed record Response(string? Url);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/whatsapp", Handle).WithName(nameof(GetWhatsappGroup)).WithSummary("Link do grupo do WhatsApp");

    private static async Task<Ok<Response>> Handle(AppDbContext db, CancellationToken ct) =>
        TypedResults.Ok(new Response(await db.SiteSettings.Select(s => s.WhatsappUrl).FirstOrDefaultAsync(ct)));
}
