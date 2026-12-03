using FluentValidation;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Fixtures;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Events;

/// <summary>Vincula um jogo já cadastrado a uma partida do calendário; o título e o resto ficam como estão.</summary>
public static class LinkEventFixture
{
    public sealed record Request(Guid FixtureId, uint Version);

    public sealed record Response(Guid Id, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.FixtureId).NotEmpty();
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}/fixture", Handle)
            .WithName(nameof(LinkEventFixture))
            .WithSummary("Vincula o evento a um jogo do calendário")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Guid id, Request request, AppDbContext db, CancellationToken ct)
    {
        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null) return TypedResults.NotFound();
        if (ev.Kind != EventKind.Match) return Invalid("fixtureId", "Só jogo pode ser vinculado ao calendário.");

        var fixture = await db.Fixtures.FirstOrDefaultAsync(f => f.Id == request.FixtureId, ct);
        if (fixture is null) return Invalid("fixtureId", "Jogo não encontrado no calendário.");
        if (await db.Events.AnyAsync(e => e.FixtureId == fixture.Id && e.Id != id, ct))
            return Invalid("fixtureId", "Esse jogo já tem um evento.");

        db.Entry(ev).Property(e => e.Version).OriginalValue = request.Version;
        ev.FixtureId = fixture.Id;
        EventFromFixture.Apply(ev, fixture);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new Response(ev.Id, ev.Version));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
