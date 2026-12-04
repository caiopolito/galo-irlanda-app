using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Text;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Events;

/// <summary>Edita um evento. O slug não muda depois de criado (links já compartilhados).</summary>
public static class UpdateEvent
{
    public sealed record Request(
        EventKind Kind,
        string Title,
        DateTimeOffset StartsAt,
        string CityCode,
        Guid? VenueId,
        string? VenueNote,
        string? Opponent,
        string? Competition,
        string? HomeTrip,
        string? DescriptionMd,
        Guid? CoverPhotoId,
        EventStatus Status,
        int? Capacity,
        int SpotsTaken,
        uint Version,
        string? TitleEn = null,
        string? VenueNoteEn = null,
        string? HomeTripEn = null);

    public sealed record Response(Guid Id, string Slug, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Kind).IsInEnum();
            RuleFor(x => x.Status).IsInEnum();
            RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
            RuleFor(x => x.StartsAt).NotEmpty();
            RuleFor(x => x.CityCode).NotEmpty().Length(3);
            RuleFor(x => x.Opponent).NotEmpty().MaximumLength(80).When(x => x.Kind == EventKind.Match)
                .WithMessage(_ => Texts.MatchNeedsOpponent);
            RuleFor(x => x.VenueNote).NotEmpty().When(x => x.VenueId is null)
                .WithMessage(_ => Texts.EventNeedsPlace);
            RuleFor(x => x.VenueNote).MaximumLength(120);
            RuleFor(x => x.HomeTrip).MaximumLength(200);
            RuleFor(x => x.TitleEn).MaximumLength(120);
            RuleFor(x => x.VenueNoteEn).MaximumLength(120);
            RuleFor(x => x.HomeTripEn).MaximumLength(200);
            RuleFor(x => x.Capacity).GreaterThan(0).When(x => x.Capacity is not null);
            RuleFor(x => x.SpotsTaken).GreaterThanOrEqualTo(0);
            RuleFor(x => x.SpotsTaken).LessThanOrEqualTo(x => x.Capacity ?? int.MaxValue)
                .WithMessage(_ => Texts.TakenOverCapacity);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateEvent))
            .WithSummary("Edita um jogo ou encontro")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Guid id, Request request, AppDbContext db, CancellationToken ct)
    {
        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null) return TypedResults.NotFound();

        var cityCode = request.CityCode.ToUpperInvariant();
        if (!await db.Cities.AnyAsync(c => c.Code == cityCode, ct))
            return Invalid("cityCode", Texts.CityNotFound);

        if (request.VenueId is { } venueId &&
            !await db.Venues.AnyAsync(v => v.Id == venueId && v.CityCode == cityCode && v.IsActive, ct))
            return Invalid("venueId", Texts.VenueNotInCity);

        if (request.CoverPhotoId is { } photoId &&
            !await db.Photos.AnyAsync(p => p.Id == photoId && p.DeletedAt == null, ct))
            return Invalid("coverPhotoId", Texts.PhotoNotFound);

        // Jogo do calendário: horário, adversário e competição são da fonte (ADR 0020); para mexer, desvincule.
        if (ev.FixtureId is not null &&
            (request.Kind != EventKind.Match || request.StartsAt.ToUniversalTime() != ev.StartsAt ||
             request.Opponent != ev.Opponent || request.Competition != ev.Competition))
            return Invalid("startsAt", Texts.FixtureReadOnly);

        // Concorrência otimista: se outra pessoa salvou antes, o SaveChanges lança e vira 409.
        db.Entry(ev).Property(e => e.Version).OriginalValue = request.Version;

        ev.Kind = request.Kind;
        ev.Title = request.Title.Trim();
        ev.TitleEn = OptionalText.Clean(request.TitleEn);
        ev.StartsAt = request.StartsAt.ToUniversalTime();
        ev.CityCode = cityCode;
        ev.VenueId = request.VenueId;
        ev.VenueNote = request.VenueNote;
        ev.VenueNoteEn = OptionalText.Clean(request.VenueNoteEn);
        ev.Opponent = request.Opponent;
        ev.Competition = request.Competition;
        ev.HomeTrip = request.HomeTrip;
        ev.HomeTripEn = OptionalText.Clean(request.HomeTripEn);
        ev.DescriptionMd = request.DescriptionMd;
        ev.CoverPhotoId = request.CoverPhotoId;
        ev.Status = request.Status;
        ev.Capacity = request.Capacity;
        ev.SpotsTaken = request.SpotsTaken;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new Response(ev.Id, ev.Slug, ev.Version));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
