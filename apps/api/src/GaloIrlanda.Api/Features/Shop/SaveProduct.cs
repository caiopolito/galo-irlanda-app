using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Text;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Cria (POST) ou edita (PUT) um produto com as variantes. Variante que sai da lista é desativada, não apagada,
/// porque pode haver pedido dela. O tipo não muda depois de criado.
/// </summary>
public static class SaveProduct
{
    /// <summary><c>Id</c> e <c>Version</c> vazios criam a variante.</summary>
    public sealed record Variant(
        Guid? Id, string Label, string? LabelEn, int PriceCents, int Stock, short SortOrder, bool IsActive, uint? Version);

    public sealed record Request(
        string Name, string? NameEn, string? Description, string? DescriptionEn, Guid? PhotoId, ProductKind Kind,
        short MemberDiscountPercent, int WeightGrams, short SortOrder, bool IsActive, IReadOnlyList<Variant> Variants, uint? Version);

    public sealed record Response(Guid Id, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
            RuleFor(x => x.NameEn).MaximumLength(80);
            RuleFor(x => x.Description).MaximumLength(500);
            RuleFor(x => x.DescriptionEn).MaximumLength(500);
            RuleFor(x => x.Kind).IsInEnum();
            RuleFor(x => x.MemberDiscountPercent).InclusiveBetween((short)0, (short)90);
            RuleFor(x => x.WeightGrams).InclusiveBetween(1, 5_000);
            RuleFor(x => x.Variants).NotEmpty();
            RuleForEach(x => x.Variants).ChildRules(v =>
            {
                v.RuleFor(x => x.Label).NotEmpty().MaximumLength(40);
                v.RuleFor(x => x.LabelEn).MaximumLength(40);
                // O Stripe não cobra menos de 50 centavos.
                v.RuleFor(x => x.PriceCents).InclusiveBetween(100, 100_000);
                v.RuleFor(x => x.Stock).InclusiveBetween(0, 100_000);
            });
        }
    }

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/products", Create).WithName("CreateProduct").WithSummary("Cria um produto").WithValidation<Request>();
        group.MapPut("/products/{id:guid}", Update).WithName("UpdateProduct").WithSummary("Edita um produto")
            .WithValidation<Request>().ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Created<Response>, ValidationProblem>> Create(
        Request request, AppDbContext db, CancellationToken ct)
    {
        if (await PhotoProblemAsync(request, db, ct) is { } problem) return problem;

        var product = new Product { Name = request.Name.Trim(), Kind = request.Kind };
        Apply(product, request);
        foreach (var variant in request.Variants) product.Variants.Add(New(product.Id, variant));
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/admin/shop/products/{product.Id}", new Response(product.Id, product.Version));
    }

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Update(
        Guid id, Request request, AppDbContext db, CancellationToken ct)
    {
        var product = await db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return TypedResults.NotFound();
        if (await PhotoProblemAsync(request, db, ct) is { } problem) return problem;

        if (request.Version is { } version) db.Entry(product).Property(p => p.Version).OriginalValue = version;
        Apply(product, request);

        var kept = request.Variants.Select(v => v.Id).OfType<Guid>().ToHashSet();
        foreach (var gone in product.Variants.Where(v => !kept.Contains(v.Id))) gone.IsActive = false;
        foreach (var variant in request.Variants)
        {
            if (product.Variants.FirstOrDefault(v => v.Id == variant.Id) is { } existing)
            {
                if (variant.Version is { } seen) db.Entry(existing).Property(v => v.Version).OriginalValue = seen;
                Apply(existing, variant);
            }
            else
            {
                db.Add(New(product.Id, variant));
            }
        }
        // Sempre grava o produto: assim uma versão velha dá conflito mesmo mudando só variantes.
        db.Entry(product).Property(p => p.Name).IsModified = true;
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(product.Id, product.Version));
    }

    private static async Task<ValidationProblem?> PhotoProblemAsync(Request request, AppDbContext db, CancellationToken ct) =>
        request.PhotoId is { } photo && !await db.Photos.AnyAsync(p => p.Id == photo && p.DeletedAt == null, ct)
            ? TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["photoId"] = [Texts.PhotoNotFound] })
            : null;

    private static void Apply(Product product, Request request)
    {
        product.Name = request.Name.Trim();
        product.NameEn = OptionalText.Clean(request.NameEn);
        product.Description = OptionalText.Clean(request.Description);
        product.DescriptionEn = OptionalText.Clean(request.DescriptionEn);
        product.PhotoId = request.PhotoId;
        product.MemberDiscountPercent = request.MemberDiscountPercent;
        product.WeightGrams = request.WeightGrams;
        product.SortOrder = request.SortOrder;
        product.IsActive = request.IsActive;
    }

    private static ProductVariant New(Guid productId, Variant variant)
    {
        var created = new ProductVariant { ProductId = productId, Label = variant.Label.Trim() };
        Apply(created, variant);
        return created;
    }

    private static void Apply(ProductVariant target, Variant source)
    {
        target.Label = source.Label.Trim();
        target.LabelEn = OptionalText.Clean(source.LabelEn);
        target.PriceCents = source.PriceCents;
        target.Stock = source.Stock;
        target.SortOrder = source.SortOrder;
        target.IsActive = source.IsActive;
    }
}
