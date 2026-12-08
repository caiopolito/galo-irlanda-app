using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Marca o pedido como entregue (ou desfaz) e como reembolsado. O dinheiro é devolvido no painel do Stripe: aqui
/// só fica o registro, e não volta estoque.
/// </summary>
public static class SetOrderStatus
{
    /// <summary><c>paid</c> (desfaz a entrega), <c>fulfilled</c> ou <c>refunded</c>.</summary>
    public sealed record Request(OrderStatus Status, uint Version);

    public sealed record Response(OrderStatus Status, DateTimeOffset? FulfilledAt, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.Status)
            .Must(s => s is OrderStatus.Paid or OrderStatus.Fulfilled or OrderStatus.Refunded)
            .WithMessage(_ => Texts.ShopOrderState);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/orders/{id:guid}/status", Handle).WithName(nameof(SetOrderStatus))
            .WithSummary("Marca a entrega ou o reembolso de um pedido").WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Guid id, Request request, AppDbContext db, CurrentUser currentUser, TimeProvider clock, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return TypedResults.NotFound();
        if (order.Status is not (OrderStatus.Paid or OrderStatus.Fulfilled))
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["status"] = [Texts.ShopOrderState] });

        db.Entry(order).Property(o => o.Version).OriginalValue = request.Version;
        order.Status = request.Status;
        if (request.Status == OrderStatus.Fulfilled)
        {
            order.FulfilledAt ??= clock.GetUtcNow();
            order.FulfilledBy ??= currentUser.Id;
        }
        else if (request.Status == OrderStatus.Paid)
        {
            order.FulfilledAt = null;
            order.FulfilledBy = null;
        }
        db.Entry(order).Property(o => o.Status).IsModified = true;
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(new Response(order.Status, order.FulfilledAt, order.Version));
    }
}
