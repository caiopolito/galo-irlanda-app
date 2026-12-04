using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Carteirinha do sócio: dados do cartão de embarque, QR code (SVG) e PDF. <c>GoogleWallet</c>/<c>AppleWallet</c>: o botão
/// de cada Wallet aparece; <c>GoogleWalletSaved</c>: o Google avisou que o sócio salvou o passe (ADR 0019).
/// </summary>
public static class GetMemberCard
{
    public sealed record Response(
        string FullName, int MemberNumber, DateTimeOffset? ValidUntil, bool IsActive, string VerificationUrl, string QrSvg,
        bool GoogleWallet, bool GoogleWalletSaved, BillingInterval? Interval, bool AppleWallet);

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/card", Handle).WithName(nameof(GetMemberCard)).WithSummary("Carteirinha com QR code");
        group.MapGet("/card.pdf", Pdf).WithName("DownloadMemberCard").WithSummary("Carteirinha em PDF")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf");
    }

    private static async Task<Results<Ok<Response>, NotFound>> Handle(
        CurrentUser currentUser, AppDbContext db, MemberCard card, MemberWallet wallet, AppleWalletPass applePass,
        CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.NotFound();

        var state = await MemberStatus.StateAsync(db, userId, ct);
        var url = card.VerificationUrl(card.Token(member));
        return TypedResults.Ok(new Response(member.FullName, member.MemberNumber, state.CurrentPeriodEnd, state.IsActive,
            url, MemberCard.QrSvg(url), wallet.IsEnabled, member.GoogleWalletSavedAt is not null, state.Interval,
            applePass.IsEnabled));
    }

    private static async Task<Results<FileContentHttpResult, NotFound>> Pdf(
        CurrentUser currentUser, AppDbContext db, MemberCard card, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var member = await db.Members.FirstOrDefaultAsync(m => m.UserId == userId, ct);
        if (member is null) return TypedResults.NotFound();

        var state = await MemberStatus.StateAsync(db, userId, ct);
        var pdf = MemberCard.Pdf(member, card.VerificationUrl(card.Token(member)), state.CurrentPeriodEnd, state.Interval);
        return TypedResults.File(pdf, "application/pdf", $"{Texts.CardFileName}-{member.MemberNumber:0000}.pdf");
    }
}
