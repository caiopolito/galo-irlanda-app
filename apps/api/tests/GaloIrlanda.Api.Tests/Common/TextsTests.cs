using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using GaloIrlanda.Api.Common.Localization;

namespace GaloIrlanda.Api.Tests.Common;

/// <summary>Texto da API sem tradução passaria despercebido: o .NET cai para o português calado (ADR 0031).</summary>
public sealed partial class TextsTests
{
    private static Dictionary<string, string> Entries(CultureInfo culture) =>
        Texts.Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    [Fact]
    public void Both_languages_have_the_same_texts_with_the_same_placeholders()
    {
        var portuguese = Entries(CultureInfo.InvariantCulture);
        var english = Entries(CultureInfo.GetCultureInfo(Languages.English));

        Assert.Equal(portuguese.Keys.Order(), english.Keys.Order());
        Assert.All(portuguese, entry =>
        {
            Assert.False(string.IsNullOrWhiteSpace(english[entry.Key]), entry.Key);
            Assert.Equal(Placeholders(entry.Value), Placeholders(english[entry.Key]));
        });
    }

    [Fact]
    public void Every_text_in_the_files_has_a_member_and_the_other_way_round()
    {
        var members = typeof(Texts).GetProperties().Select(p => p.Name)
            .Concat(typeof(Texts).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => !m.IsSpecialName && m.ReturnType == typeof(string))
                .Select(m => m.Name));

        Assert.Equal(Entries(CultureInfo.InvariantCulture).Keys.Order(), members.Order());
    }

    private static IEnumerable<string> Placeholders(string text) =>
        PlaceholderPattern().Matches(text).Select(m => m.Value).Order();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderPattern();
}
