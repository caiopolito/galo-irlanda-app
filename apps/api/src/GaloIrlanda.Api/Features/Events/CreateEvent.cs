using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Text;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Fixtures;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Events;

public static class CreateEvent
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
        bool Publish,
        /// <summary>Jogo do calendário: horário, adversário e competição vêm dele e o título nasce "Atlético x Adversário".</summary>
        Guid? FixtureId = null,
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
        group.MapPost("/", Handle)
            .WithName(nameof(CreateEvent))
            .WithSummary("Cria um jogo ou encontro")
            .WithValidation<Request>();

    private static async Task<Results<Created<Response>, ValidationProblem>> Handle(
        Request request, AppDbContext db, CancellationToken ct)
    {
        var cityCode = request.CityCode.ToUpperInvariant();
        if (!await db.Cities.AnyAsync(c => c.Code == cityCode, ct))
            return Invalid("cityCode", Texts.CityNotFound);

        if (request.VenueId is { } venueId &&
            !await db.Venues.AnyAsync(v => v.Id == venueId && v.CityCode == cityCode && v.IsActive, ct))
            return Invalid("venueId", Texts.VenueNotInCity);

        if (request.CoverPhotoId is { } photoId &&
            !await db.Photos.AnyAsync(p => p.Id == photoId && p.DeletedAt == null, ct))
            return Invalid("coverPhotoId", Texts.PhotoNotFound);

        Fixture? fixture = null;
        if (request.FixtureId is { } fixtureId)
        {
            fixture = await db.Fixtures.FirstOrDefaultAsync(f => f.Id == fixtureId, ct);
            if (fixture is null) return Invalid("fixtureId", Texts.FixtureNotFound);
            if (await db.Events.AnyAsync(e => e.FixtureId == fixtureId, ct))
                return Invalid("fixtureId", Texts.FixtureTaken);
        }

        var startsAt = fixture?.StartsAt ?? request.StartsAt.ToUniversalTime();
        var title = fixture is null ? request.Title.Trim() : EventFromFixture.Title(fixture.Opponent);
        var ev = new Event
        {
            Slug = Slug.From($"{startsAt:yyyy-MM-dd} {title}"),
            Kind = fixture is null ? request.Kind : EventKind.Match,
            Title = title,
            TitleEn = OptionalText.Clean(request.TitleEn),
            StartsAt = startsAt,
            CityCode = cityCode,
            VenueId = request.VenueId,
            VenueNote = request.VenueNote,
            VenueNoteEn = OptionalText.Clean(request.VenueNoteEn),
            Opponent = request.Opponent,
            Competition = request.Competition,
            HomeTrip = request.HomeTrip,
            HomeTripEn = OptionalText.Clean(request.HomeTripEn),
            DescriptionMd = request.DescriptionMd,
            CoverPhotoId = request.CoverPhotoId,
            Status = request.Status,
            Capacity = request.Capacity,
            SpotsTaken = request.SpotsTaken,
            IsPublished = request.Publish,
        };
        if (fixture is not null)
        {
            ev.FixtureId = fixture.Id;
            EventFromFixture.Apply(ev, fixture);
        }
        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/admin/events/{ev.Id}", new Response(ev.Id, ev.Slug, ev.Version));
    }

    private static ValidationProblem Invalid(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
