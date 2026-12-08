using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>Abre um lote de encomendas de um produto sob encomenda.</summary>
public static class OpenBatch
{
    public sealed record Request(DateTimeOffset ClosesAt, int MinimumQuantity);

    public sealed record Response(Guid Id, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.MinimumQuantity).InclusiveBetween(1, 10_000);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/products/{productId:guid}/batches", Handle).WithName(nameof(OpenBatch))
            .WithSummary("Abre um lote de encomendas").WithValidation<Request>();

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Guid productId, Request request, AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null) return TypedResults.NotFound();
        if (product.Kind != ProductKind.Batch) return Invalid("product", Texts.ShopNotBatchProduct);
        if (request.ClosesAt <= clock.GetUtcNow()) return Invalid("closesAt", Texts.ShopBatchDateInPast);
        if (await db.ProductBatches.AnyAsync(b => b.ProductId == productId && b.Status == BatchStatus.Open, ct))
            return Invalid("product", Texts.ShopBatchAlreadyOpen);

        var batch = new ProductBatch
        {
            ProductId = productId, ClosesAt = request.ClosesAt.ToUniversalTime(), MinimumQuantity = request.MinimumQuantity,
        };
        db.ProductBatches.Add(batch);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(batch.Id, batch.Version));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
