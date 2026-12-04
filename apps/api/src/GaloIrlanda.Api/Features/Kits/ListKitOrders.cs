using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Kits;

/// <summary>Kits pagos, a entregar primeiro (o mais antigo no topo). Busca por nome, e-mail ou número de sócio.</summary>
public static class ListKitOrders
{
    public sealed record Item(
        Guid Id, int MemberNumber, string FullName, string Email, string? Phone, string CityCode,
        DateTimeOffset PurchasedAt, DateTimeOffset? DeliveredAt, string? DeliveredByName, uint Version);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", Handle).WithName(nameof(ListKitOrders)).WithSummary("Lista os kits pagos e a entrega");

    private static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PageRequest page, AppDbContext db, CancellationToken ct, bool? delivered = null, string? search = null)
    {
        var members = db.Members.Where(m => m.User.Status != UserStatus.Erased);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            members = int.TryParse(term, out var number)
                ? members.Where(m => m.MemberNumber == number)
                : members.Where(m => EF.Functions.ILike(m.FullName, $"%{term}%") || EF.Functions.ILike(m.User.Email, $"%{term}%"));
        }

        var orders = db.KitOrders.AsQueryable();
        if (delivered is { } wanted) orders = orders.Where(k => (k.DeliveredAt != null) == wanted);

        var result = await (
                from order in orders
                join member in members on order.UserId equals member.UserId
                orderby order.DeliveredAt != null, order.PurchasedAt, order.Id
                select new Item(
                    order.Id, member.MemberNumber, member.FullName, member.User.Email, member.Phone, member.CityCode!.Trim(),
                    order.PurchasedAt, order.DeliveredAt,
                    db.Users.Where(u => u.Id == order.DeliveredBy).Select(u => u.DisplayName).FirstOrDefault(),
                    order.Version))
            .ToPagedAsync(page, ct);

        return TypedResults.Ok(result);
    }
}
