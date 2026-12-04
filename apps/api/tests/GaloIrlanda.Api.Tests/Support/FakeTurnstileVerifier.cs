using GaloIrlanda.Api.Integrations.Turnstile;

namespace GaloIrlanda.Api.Tests.Support;

public sealed class FakeTurnstileVerifier : ITurnstileVerifier
{
    public TurnstileResult Result { get; set; } = TurnstileResult.Passed;

    public Task<TurnstileResult> CheckAsync(string? token, string? ip, CancellationToken ct) => Task.FromResult(Result);
}
