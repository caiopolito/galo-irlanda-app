using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>Descadastro das novidades pelo link do e-mail, sem login. Por POST: scanners de e-mail só abrem links.</summary>
public static class Unsubscribe
{
    public sealed record Request(string Token);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(1000);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/unsubscribe", Handle).WithName(nameof(Unsubscribe)).WithSummary("Para de receber novidades")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<NoContent, ValidationProblem>> Handle(
        Request request, AppDbContext db, NewsletterLinks links, CancellationToken ct)
    {
        if (links.ReadEmail(request.Token) is not { } email)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["token"] = [Texts.LinkInvalid] });

        db.NewsletterSubscribers.RemoveRange(await db.NewsletterSubscribers.Where(s => s.Email == email).ToListAsync(ct));
        if (await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct) is { } user) user.NewsletterConsentedAt = null;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
