using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using PhoneNumbers;

namespace GaloIrlanda.Api.Common.Validation;

/// <summary>Telefones com código do país, conferidos pelo tamanho de cada um e guardados em E.164 (ADR 0029).</summary>
public static class PhoneRules
{
    private static readonly PhoneNumberUtil Util = PhoneNumberUtil.GetInstance();

    public static string Message => Texts.PhoneInvalid;

    public static bool IsValid(string? value) => Parse(value) is not null;

    public static IRuleBuilderOptions<T, string?> PhoneNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(IsValid).WithMessage(_ => Message);

    /// <summary>"+353 85 123 4567" → "+353851234567". Use depois de validar.</summary>
    public static string Normalize(string value) => Util.Format(
        Parse(value) ?? throw new ArgumentException("Telefone inválido.", nameof(value)), PhoneNumberFormat.E164);

    private static PhoneNumbers.PhoneNumber? Parse(string? value)
    {
        var text = value?.Trim();
        // Sem letras: a biblioteca as converteria em dígitos, como num teclado de telefone.
        if (text is null || text.Length > 30 || !text.StartsWith('+')
            || !text[1..].All(c => char.IsAsciiDigit(c) || c is ' ' or '(' or ')' or '-')) return null;
        try
        {
            var number = Util.Parse(text, null);
            // "Possível" olha só o tamanho: exigir um número "válido" recusaria faixas novas das operadoras.
            return Util.IsPossibleNumber(number) ? number : null;
        }
        catch (NumberParseException)
        {
            return null;
        }
    }
}
