using System.Text.RegularExpressions;

namespace GaloIrlanda.Api.Features.Shop;

internal static partial class Eircodes
{
    [GeneratedRegex("^([A-Za-z][0-9]{2}|[Dd]6[Ww]) ?[0-9A-Za-z]{4}$")]
    private static partial Regex Pattern();

    public static bool IsValid(string? eircode) => eircode is not null && Pattern().IsMatch(eircode.Trim());

    /// <summary>"d02x285" vira "D02 X285".</summary>
    public static string Normalize(string eircode)
    {
        var code = eircode.Replace(" ", "").ToUpperInvariant();
        return $"{code[..3]} {code[3..]}";
    }
}
