using GaloIrlanda.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Health;

/// <summary>
/// API <b>e banco</b> no ar, para o monitor de fora (docs/monitoring.md). Aceita <c>HEAD</c>, o único método do
/// plano grátis do UptimeRobot. O <c>/health</c> do Fly continua sem tocar no banco, para o Neon poder dormir.
/// </summary>
public static class GetReadiness
{
    public const string Path = "/health/ready";

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapMethods(Path, [HttpMethods.Get, HttpMethods.Head], Handle)
            .WithName(nameof(GetReadiness))
            .ExcludeFromDescription()
            .AllowAnonymous();

    private static async Task<Results<Ok, StatusCodeHttpResult>> Handle(AppDbContext db, CancellationToken ct) =>
        await db.Database.CanConnectAsync(ct)
            ? TypedResults.Ok()
            : TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
}
