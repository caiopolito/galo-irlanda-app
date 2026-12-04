namespace GaloIrlanda.Api.Common.Text;

public static class OptionalText
{
    /// <summary>Campo opcional em branco vira nulo: é o nulo que faz o inglês cair para o português (ADR 0032).</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
