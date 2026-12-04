using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Features.MemberArea;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>
/// Edita o próprio perfil. Para sócios, nome, telefone e cidade vão também para a ficha (enquanto
/// <c>members</c> tiver essas colunas, ADR 0026), e desligar a marcação em fotos remove as existentes.
/// </summary>
public static class UpdateAccount
{
    public sealed record Request(
        string DisplayName, string FullName, string Phone, string? CityCode, bool Newsletter, bool? PhotoTagOptIn,
        uint Version);

    public sealed record Response(uint Version);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
            RuleFor(x => x.Phone).PhoneNumber();
            RuleFor(x => x.CityCode).Length(3).When(x => !string.IsNullOrEmpty(x.CityCode));
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/", Handle).WithName(nameof(UpdateAccount)).WithSummary("Edita o perfil da conta")
            .WithValidation<Request>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Results<Ok<Response>, ValidationProblem>> Handle(
        Request request, CurrentUser currentUser, AppDbContext db, MemberWallet wallet, TimeProvider clock,
        CancellationToken ct)
    {
        var cityCode = string.IsNullOrEmpty(request.CityCode) ? null : request.CityCode.ToUpperInvariant();
        if (cityCode is not null && !await db.Cities.AnyAsync(c => c.Code == cityCode, ct))
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["cityCode"] = [Texts.CityNotFound] });

        var user = await db.Users.SingleAsync(u => u.Id == currentUser.Id, ct);
        db.Entry(user).Property(u => u.Version).OriginalValue = request.Version;
        user.DisplayName = request.DisplayName.Trim();
        user.FullName = request.FullName.Trim();
        user.Phone = PhoneRules.Normalize(request.Phone);
        user.CityCode = cityCode;
        user.NewsletterConsentedAt = request.Newsletter ? user.NewsletterConsentedAt ?? clock.GetUtcNow() : null;
        // O consentimento passa a morar na conta: contato guardado antes, com o mesmo e-mail, sai.
        db.NewsletterSubscribers.RemoveRange(
            await db.NewsletterSubscribers.Where(s => s.Email == user.Email).ToListAsync(ct));

        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == user.Id, ct);
        var nameChanged = false;
        if (member is not null)
        {
            nameChanged = member.FullName != user.FullName;
            member.FullName = user.FullName;
            member.Phone = user.Phone;
            member.CityCode = cityCode ?? member.CityCode;
            member.PhotoTagOptIn = request.PhotoTagOptIn ?? member.PhotoTagOptIn;
            if (!member.PhotoTagOptIn)
                db.PhotoTags.RemoveRange(await db.PhotoTags.Where(t => t.UserId == user.Id).ToListAsync(ct));
        }

        await db.SaveChangesAsync(ct);
        if (nameChanged) await wallet.SyncAsync(user.Id, ct);

        return TypedResults.Ok(new Response(user.Version));
    }
}
