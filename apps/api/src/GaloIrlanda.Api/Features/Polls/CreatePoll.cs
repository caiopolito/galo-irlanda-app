using FluentValidation;
using GaloIrlanda.Api.Common.Text;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Polls;

public static class CreatePoll
{
    public sealed record Request(
        string Title, string? Description, string? HandNote, bool IsSecret, DateTimeOffset OpensAt, DateTimeOffset ClosesAt,
        IReadOnlyList<string> Options, bool Publish,
        string? TitleEn = null, string? DescriptionEn = null, string? HandNoteEn = null,
        IReadOnlyList<string>? OptionsEn = null);

    public sealed record Response(Guid Id, uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            PollRules.Apply(this, x => x.Title, x => x.OpensAt, x => x.ClosesAt, x => x.Options, x => x.OptionsEn);
            RuleFor(x => x.Description).MaximumLength(1000);
            RuleFor(x => x.HandNote).MaximumLength(80);
            RuleFor(x => x.TitleEn).MaximumLength(160);
            RuleFor(x => x.DescriptionEn).MaximumLength(1000);
            RuleFor(x => x.HandNoteEn).MaximumLength(80);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", Handle).WithName(nameof(CreatePoll)).WithSummary("Cria uma votação").WithValidation<Request>();

    private static async Task<Created<Response>> Handle(Request request, AppDbContext db, CancellationToken ct)
    {
        var poll = new Poll
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            HandNote = request.HandNote,
            TitleEn = OptionalText.Clean(request.TitleEn),
            DescriptionEn = OptionalText.Clean(request.DescriptionEn),
            HandNoteEn = OptionalText.Clean(request.HandNoteEn),
            IsSecret = request.IsSecret,
            OpensAt = request.OpensAt.ToUniversalTime(),
            ClosesAt = request.ClosesAt.ToUniversalTime(),
            IsPublished = request.Publish,
        };
        for (short i = 0; i < request.Options.Count; i++)
            poll.Options.Add(new PollOption
            {
                PollId = poll.Id,
                Label = request.Options[i].Trim(),
                LabelEn = OptionalText.Clean(request.OptionsEn?.ElementAtOrDefault(i)),
                SortOrder = i,
            });

        db.Polls.Add(poll);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/admin/polls/{poll.Id}", new Response(poll.Id, poll.Version));
    }
}
