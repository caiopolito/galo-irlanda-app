using System.Globalization;
using System.Text;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>CSV de quem aceitou receber novidades (com ou sem conta), cada linha com o link de descadastro.</summary>
public static class ExportNewsletter
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/export", Handle).WithName(nameof(ExportNewsletter)).WithSummary("Baixa a lista de novidades (CSV)")
            .Produces(StatusCodes.Status200OK, contentType: "text/csv");

    private static async Task<FileContentHttpResult> Handle(
        AppDbContext db, NewsletterLinks links, CancellationToken ct)
    {
        var accounts = await db.Users
            .Where(u => u.Status == UserStatus.Active && u.NewsletterConsentedAt != null)
            .Select(u => new { u.Email, Name = u.FullName ?? u.DisplayName, ConsentedAt = u.NewsletterConsentedAt!.Value })
            .ToListAsync(ct);
        var others = await db.NewsletterSubscribers.Select(s => new { s.Email, s.Name, s.ConsentedAt }).ToListAsync(ct);

        var csv = new StringBuilder("email,nome,consentimento,descadastro\r\n");
        foreach (var contact in accounts.Concat(others).DistinctBy(c => c.Email.ToLowerInvariant()).OrderBy(c => c.Name))
        {
            var date = contact.ConsentedAt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            csv.Append(string.Join(',', Cell(contact.Email), Cell(contact.Name), Cell(date),
                Cell(links.UnsubscribeUrl(contact.Email)))).Append("\r\n");
        }

        // Com BOM: sem ele o Excel erra os acentos.
        byte[] bytes = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
        return TypedResults.File(bytes, "text/csv; charset=utf-8", "galo-irlanda-novidades.csv");
    }

    /// <summary>Entre aspas; texto que a planilha leria como fórmula ganha um apóstrofo.</summary>
    private static string Cell(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
