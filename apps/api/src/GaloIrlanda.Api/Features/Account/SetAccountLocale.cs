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
/// A pessoa escolheu o idioma no site: vale para os e-mails, o Stripe e a carteirinha (ADR 0031).
/// Sem versão: é uma preferência só, e a última escolha ganha.
/// </summary>
public static class SetAccountLocale
{
    public sealed record Request(string Locale);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() => RuleFor(x => x.Locale).Must(l => Languages.All.Contains(l))
            .WithMessage(_ => Texts.LanguageInvalid);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/locale", Handle).WithName(nameof(SetAccountLocale)).WithSummary("Guarda o idioma da conta")
            .WithValidation<Request>();

    private static async Task<NoContent> Handle(
        Request request, CurrentUser currentUser, AppDbContext db, MemberWallet wallet, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var user = await db.Users.SingleAsync(u => u.Id == userId, ct);
        if (user.Locale != request.Locale)
        {
            user.Locale = request.Locale;
            await db.SaveChangesAsync(ct);
            await wallet.SyncAsync(userId, ct);
        }
        return TypedResults.NoContent();
    }
}
