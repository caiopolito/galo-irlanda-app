using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Fecha o lote (vai para o fabricante), cancela (os pedidos são reembolsados no Stripe, um a um) ou prorroga o
/// prazo, uma única vez.
/// </summary>
public static class UpdateBatch
{
    /// <summary>Com <c>ClosesAt</c> o lote é prorrogado; sem ele, vale o <c>Status</c>.</summary>
    public sealed record Request(BatchStatus Status, uint Version, DateTimeOffset? ClosesAt = null);

    public sealed record Response(uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.Status).IsInEnum();
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/batches/{id:guid}", Handle).WithName(nameof(UpdateBatch))
            .WithSummary("Fecha, cancela ou prorroga um lote").WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Guid id, Request request, AppDbContext db, CancellationToken ct)
    {
        var batch = await db.ProductBatches.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (batch is null) return TypedResults.NotFound();
        db.Entry(batch).Property(b => b.Version).OriginalValue = request.Version;

        // Lote fechado ainda pode ser cancelado (o fabricante não fez); cancelado não volta.
        if (batch.Status == BatchStatus.Canceled || (batch.Status == BatchStatus.Closed && request.Status != BatchStatus.Canceled))
            return Invalid("status", Texts.ShopBatchNotOpen);

        if (request.ClosesAt is { } closesAt)
        {
            if (batch.Extended) return Invalid("closesAt", Texts.ShopBatchAlreadyExtended);
            if (closesAt <= batch.ClosesAt) return Invalid("closesAt", Texts.ShopBatchDateInPast);
            batch.ClosesAt = closesAt.ToUniversalTime();
            batch.Extended = true;
        }
        else
        {
            batch.Status = request.Status;
        }
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(batch.Version));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
