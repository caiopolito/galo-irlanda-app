using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace GaloIrlanda.Api.Common.Localization;

/// <summary>
/// Os idiomas do site (ADR 0031). O do pedido vem do <c>Accept-Language</c> (ou <c>?ui-culture=</c> em
/// download) e fica em <see cref="CultureInfo.CurrentUICulture"/>. Formatação de números e datas não muda.
/// </summary>
public static class Languages
{
    public const string Portuguese = "pt-BR";
    public const string English = "en";

    public static readonly string[] All = [Portuguese, English];

    /// <summary>Idioma do pedido atual.</summary>
    public static string Current => Of(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    /// <summary>Qualquer valor gravado ou recebido vira um idioma do site; o padrão é português.</summary>
    public static string Of(string? value) =>
        value is not null && value.StartsWith(English, StringComparison.OrdinalIgnoreCase) ? English : Portuguese;

    /// <summary>"/member" → "/en/member" em inglês: o mesmo endereço que o site usa.</summary>
    public static string Path(string? language, string path) => Of(language) == English ? $"/en{path}" : path;

    /// <summary>
    /// Escreve no idioma de uma pessoa, que pode não ser o do pedido (e-mail do webhook, passe do Wallet).
    /// Use com <c>using</c> em volta só da montagem do texto.
    /// </summary>
    public static IDisposable Use(string? language)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(Of(language));
        return new Restore(previous);
    }

    public static IApplicationBuilder UseGaloLanguages(this IApplicationBuilder app)
    {
        CultureInfo[] ui = [.. All.Select(CultureInfo.GetCultureInfo)];
        return app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, ui[0]),
            SupportedCultures = [CultureInfo.InvariantCulture],
            SupportedUICultures = ui,
        });
    }

    private sealed class Restore(CultureInfo previous) : IDisposable
    {
        public void Dispose() => CultureInfo.CurrentUICulture = previous;
    }
}
