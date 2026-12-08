using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using GaloIrlanda.Api.Common.Localization;

namespace GaloIrlanda.Api.Common.Validation;

/// <summary>Valida o argumento <typeparamref name="T"/> com FluentValidation antes do handler.</summary>
public sealed class ValidationFilter<T> : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (context.Arguments.OfType<T>().FirstOrDefault() is not { } argument)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: Texts.RequestBodyMissing);
        }

        var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<T>>();
        var result = await validator.ValidateAsync(argument, context.HttpContext.RequestAborted);
        if (result.IsValid) return await next(context);

        return TypedResults.ValidationProblem(result.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(FieldLabels.Message).ToArray()));
    }
}

public static class ValidationExtensions
{
    public static RouteHandlerBuilder WithValidation<T>(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter<ValidationFilter<T>>().ProducesValidationProblem();
}

/// <summary>
/// Troca o nome do campo no código ("name", "Full Name") pelo rótulo da tela, no idioma de quem pediu
/// (<c>Field.*</c> nos dois <c>.resx</c>). Mensagem própria, sem o nome do campo, passa como está.
/// </summary>
public static class FieldLabels
{
    /// <summary>"Variants[0].Label" → "Label".</summary>
    public static string? Find(string propertyName)
    {
        var field = propertyName.Split('.')[^1].Split('[')[0];
        return field.Length == 0
            ? null
            : Texts.Resources.GetString($"Field.{char.ToUpperInvariant(field[0])}{field[1..]}");
    }

    public static string Message(ValidationFailure failure) =>
        failure.FormattedMessagePlaceholderValues?.GetValueOrDefault("PropertyName") is string shown
        && Find(failure.PropertyName) is { } label
            ? failure.ErrorMessage.Replace($"'{shown}'", label)
            : failure.ErrorMessage;
}
