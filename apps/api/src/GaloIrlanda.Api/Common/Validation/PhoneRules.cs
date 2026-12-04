using FluentValidation;

namespace GaloIrlanda.Api.Common.Validation;

public static class PhoneRules
{
    /// <summary>Telefone de qualquer país: dígitos, espaços, parênteses e hífen, com "+" opcional na frente.</summary>
    public static IRuleBuilderOptions<T, string?> PhoneNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is not null && value.Trim().Length <= 30
                && value.Trim().TrimStart('+').All(c => char.IsAsciiDigit(c) || c is ' ' or '(' or ')' or '-')
                && value.Count(char.IsAsciiDigit) >= 7)
            .WithMessage("Informe um telefone válido, com o código do país (ex.: +353 85 123 4567).");
}
