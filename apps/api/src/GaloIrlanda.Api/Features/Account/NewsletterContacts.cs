using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

public static class NewsletterContacts
{
    /// <summary>
    /// Quem tinha ficado só na lista de novidades e volta a ter conta leva o consentimento junto (ADR 0028).
    /// Chame ao criar um usuário; o <c>SaveChangesAsync</c> é de quem chama.
    /// </summary>
    public static async Task AbsorbAsync(AppDbContext db, User user, CancellationToken ct)
    {
        if (await db.NewsletterSubscribers.FirstOrDefaultAsync(s => s.Email == user.Email, ct) is not { } contact) return;
        user.NewsletterConsentedAt = contact.ConsentedAt;
        db.NewsletterSubscribers.Remove(contact);
    }
}
