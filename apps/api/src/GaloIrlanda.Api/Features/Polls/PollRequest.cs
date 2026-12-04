using FluentValidation;
using GaloIrlanda.Api.Common.Localization;

namespace GaloIrlanda.Api.Features.Polls;

/// <summary>Campos comuns de criação e edição de votação (usados por <see cref="CreatePoll"/> e <see cref="UpdatePoll"/>).</summary>
internal static class PollRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, string> title, Func<T, DateTimeOffset> opens,
        Func<T, DateTimeOffset> closes, Func<T, IReadOnlyList<string>> options,
        Func<T, IReadOnlyList<string>?> optionsEn)
    {
        v.RuleFor(x => title(x)).NotEmpty().MaximumLength(160).OverridePropertyName("title");
        v.RuleFor(x => closes(x)).GreaterThan(x => opens(x)).OverridePropertyName("closesAt")
            .WithMessage(_ => Texts.PollClosesAfterOpening);
        v.RuleFor(x => options(x)).Must(o => o.Count is >= 2 and <= 10).OverridePropertyName("options")
            .WithMessage(_ => Texts.PollOptionCount);
        v.RuleForEach(x => options(x)).NotEmpty().MaximumLength(120).OverridePropertyName("options");
        // Inglês é opcional, mas pela metade a lista ficaria desalinhada: nenhuma ou uma para cada opção.
        v.RuleFor(x => optionsEn(x)).Must((x, en) => en is null or { Count: 0 } || en.Count == options(x).Count)
            .OverridePropertyName("optionsEn").WithMessage(_ => Texts.PollEnglishOptionCount);
        v.RuleForEach(x => optionsEn(x)).NotEmpty().MaximumLength(120).OverridePropertyName("optionsEn");
    }
}
