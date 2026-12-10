using System.Text.Encodings.Web;
using System.Text.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Integrations.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>
/// "Baixar meus dados" (GDPR art. 15 e 20; ADR 0010): um JSON com o que o site guarda sobre quem está logado.
/// Nunca leva segredos (hashes de token, sessão, avisos de Wallet), dados de outras pessoas nem o voto de
/// votação secreta, que não se liga a ninguém. Dado novo sobre a pessoa precisa entrar aqui.
/// </summary>
public static class ExportMyData
{
    public const string FileName = "galo-irlanda-my-data.json";

    public sealed record Profile(
        string Email, string DisplayName, string? FullName, string? Phone, string? CityCode, string? Language,
        DateTimeOffset? NewsletterConsentedAt, DateTimeOffset CreatedAt, DateTimeOffset? LastLoginAt,
        IReadOnlyList<string> Roles);

    public sealed record SignInAccount(string Provider, string ProviderId, DateTimeOffset LinkedAt);

    public sealed record Membership(
        int Number, string FullName, string? Phone, string? CityCode, DateTimeOffset JoinedAt, string ReferralCode,
        bool JoinedByReferral, bool PhotoTagOptIn, DateTimeOffset? SavedToGoogleWalletAt, int AppleWalletDevices);

    public sealed record Payment(
        string Status, string Interval, DateTimeOffset? CurrentPeriodEnd, bool CancelsAtPeriodEnd, DateTimeOffset CreatedAt,
        string Store, string? StripeCustomerId, string? StripeSubscriptionId, string? AppleOriginalTransactionId);

    public sealed record Kit(DateTimeOffset PurchasedAt, DateTimeOffset? DeliveredAt);

    public sealed record ShopOrder(
        int Number, string Status, string Delivery, int TotalCents, DateTimeOffset CreatedAt, string? Address,
        IReadOnlyList<string> Items);

    public sealed record Rsvp(string Event, DateTimeOffset StartsAt, string Answer, DateTimeOffset AnsweredAt);

    /// <summary><c>Choice</c> só em votação aberta.</summary>
    public sealed record Vote(string Poll, bool Secret, DateTimeOffset VotedAt, string? Choice);

    public sealed record TaggedPhoto(string? Title, string? Url, DateTimeOffset TaggedAt);

    public sealed record SignedInDevice(string? Browser, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt, DateTimeOffset ExpiresAt);

    public sealed record Response(
        DateTimeOffset ExportedAt, string Note, Profile Profile, IReadOnlyList<SignInAccount> SignInAccounts,
        Membership? Membership, IReadOnlyList<Payment> Subscriptions, IReadOnlyList<Kit> WelcomeKits,
        IReadOnlyList<ShopOrder> ShopOrders,
        IReadOnlyList<Rsvp> Rsvps, IReadOnlyList<Vote> Votes, IReadOnlyList<TaggedPhoto> Photos,
        IReadOnlyList<SignedInDevice> Sessions);

    private const string Note =
        "Payments, receipts and card details are held by Stripe, or by Apple for purchases made in the iPhone app. Choices in secret polls are not linked to anyone. " +
        "For anything else, write to privacy@galoirlanda.com.";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/export", Handle).WithName(nameof(ExportMyData)).WithSummary("Baixa os dados da própria conta (JSON)")
            .Produces<Response>(StatusCodes.Status200OK, "application/json");

    private static async Task<FileContentHttpResult> Handle(
        CurrentUser currentUser, AppDbContext db, IObjectStorage storage, IOptions<JsonOptions> json, TimeProvider clock,
        HttpContext http, CancellationToken ct)
    {
        var userId = currentUser.Id!.Value;
        var user = await db.Users.AsNoTracking().Include(u => u.Roles).SingleAsync(u => u.Id == userId, ct);
        var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.UserId == userId, ct);

        var logins = await db.ExternalLogins.Where(l => l.UserId == userId).OrderBy(l => l.CreatedAt)
            .Select(l => new SignInAccount(l.Provider, l.Subject, l.CreatedAt)).ToListAsync(ct);
        var appleDevices = await db.AppleWalletRegistrations.CountAsync(r => r.UserId == userId, ct);

        var subscriptions = (await db.Subscriptions.AsNoTracking().Where(s => s.UserId == userId)
                .OrderBy(s => s.CreatedAt).ToListAsync(ct))
            .Select(s => new Payment(s.Status, s.BillingInterval.ToString().ToLowerInvariant(), s.CurrentPeriodEnd,
                s.CancelAtPeriodEnd, s.CreatedAt, s.Store.ToString().ToLowerInvariant(), s.StripeCustomerId,
                s.StripeSubscriptionId, s.AppleOriginalTransactionId))
            .ToList();
        var kits = await db.KitOrders.Where(k => k.UserId == userId).OrderBy(k => k.PurchasedAt)
            .Select(k => new Kit(k.PurchasedAt, k.DeliveredAt)).ToListAsync(ct);

        var orders = await db.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId).OrderBy(o => o.CreatedAt).ToListAsync(ct);

        var rsvps = (await db.EventRsvps.Where(r => r.UserId == userId)
                .Join(db.Events, r => r.EventId, e => e.Id, (r, e) => new { e.Title, e.StartsAt, r.Answer, r.UpdatedAt })
                .OrderBy(r => r.StartsAt).ToListAsync(ct))
            .Select(r => new Rsvp(r.Title, r.StartsAt, r.Answer.ToString(), r.UpdatedAt))
            .ToList();

        var votes = await db.PollParticipations.Where(p => p.UserId == userId)
            .Join(db.Polls, p => p.PollId, poll => poll.Id, (p, poll) => new { p.PollId, p.VotedAt, poll.Title, poll.IsSecret })
            .OrderBy(v => v.VotedAt).ToListAsync(ct);
        // Só votação aberta grava quem votou no voto.
        var choices = await db.PollBallots.Where(b => b.UserId == userId)
            .Join(db.Set<Domain.PollOption>(), b => b.OptionId, o => o.Id, (b, o) => new { b.PollId, o.Label })
            .ToListAsync(ct);

        var photos = await db.PhotoTags.Where(t => t.UserId == userId)
            .Join(db.Photos, t => t.PhotoId, p => p.Id, (t, p) => new { p.Id, p.Title, p.DeletedAt, t.CreatedAt })
            .OrderBy(p => p.CreatedAt).ToListAsync(ct);

        var sessions = await db.Sessions.Where(s => s.UserId == userId && s.RevokedAt == null).OrderBy(s => s.CreatedAt)
            .Select(s => new SignedInDevice(s.UserAgent, s.CreatedAt, s.LastSeenAt, s.ExpiresAt)).ToListAsync(ct);

        var response = new Response(
            clock.GetUtcNow(), Note,
            new Profile(user.Email, user.DisplayName, user.FullName, user.Phone, user.CityCode?.Trim(), user.Locale,
                user.NewsletterConsentedAt, user.CreatedAt, user.LastLoginAt, user.Roles.Select(r => r.Role).Order().ToList()),
            logins,
            member is null
                ? null
                : new Membership(member.MemberNumber, member.FullName, member.Phone, member.CityCode?.Trim(), member.JoinedAt,
                    member.ReferralCode, member.ReferredBy is not null, member.PhotoTagOptIn, member.GoogleWalletSavedAt, appleDevices),
            subscriptions, kits,
            orders.Select(o => new ShopOrder(
                o.Number, o.Status.ToString(), o.Delivery.ToString(), o.TotalCents, o.CreatedAt,
                o.AddressLine1 is null ? null : string.Join(", ", new[]
                    { o.ShippingName, o.AddressLine1, o.AddressLine2, o.Town, o.County, o.Eircode }.Where(x => x is not null)),
                o.Items.Select(i => $"{i.Quantity} x {i.ProductName} ({i.VariantLabel})").ToList())).ToList(),
            rsvps,
            votes.Select(v => new Vote(v.Title, v.IsSecret, v.VotedAt,
                v.IsSecret ? null : choices.FirstOrDefault(c => c.PollId == v.PollId)?.Label)).ToList(),
            photos.Select(p => new TaggedPhoto(p.Title,
                p.DeletedAt is null ? $"{storage.PhotoBaseUrl(p.Id)}1024.webp" : null, p.CreatedAt)).ToList(),
            sessions);

        var options = new JsonSerializerOptions(json.Value.SerializerOptions)
        {
            WriteIndented = true,
            // Arquivo para a pessoa ler: acentos como são.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        http.Response.Headers.CacheControl = "no-store";
        return TypedResults.File(JsonSerializer.SerializeToUtf8Bytes(response, options), "application/json", FileName);
    }
}
