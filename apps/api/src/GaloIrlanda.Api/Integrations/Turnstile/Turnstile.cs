using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.Turnstile;

public sealed class TurnstileOptions
{
    public string? SecretKey { get; set; }
}

public enum TurnstileResult { Passed, Rejected, Unavailable }

/// <summary>Verificação anti-robô dos formulários abertos (ADR 0026). Interface para os testes não falarem com a Cloudflare.</summary>
public interface ITurnstileVerifier
{
    Task<TurnstileResult> CheckAsync(string? token, string? ip, CancellationToken ct);
}

public sealed class CloudflareTurnstileVerifier(
    HttpClient http, IOptions<TurnstileOptions> options, ILogger<CloudflareTurnstileVerifier> log) : ITurnstileVerifier
{
    private const string Url = "https://challenges.cloudflare.com/turnstile/v0/siteverify";

    private sealed record Reply(bool Success);

    public async Task<TurnstileResult> CheckAsync(string? token, string? ip, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return TurnstileResult.Rejected;
        var fields = new Dictionary<string, string> { ["secret"] = options.Value.SecretKey!, ["response"] = token };
        if (!string.IsNullOrEmpty(ip)) fields["remoteip"] = ip;
        try
        {
            using var response = await http.PostAsync(Url, new FormUrlEncodedContent(fields), ct);
            response.EnsureSuccessStatusCode();
            var reply = await response.Content.ReadFromJsonAsync<Reply>(ct);
            return reply?.Success == true ? TurnstileResult.Passed : TurnstileResult.Rejected;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            log.LogError(ex, "Não foi possível consultar o Turnstile");
            return TurnstileResult.Unavailable;
        }
    }
}

/// <summary>Sem a chave: em desenvolvimento deixa passar; em produção fecha a porta em vez de ficar sem proteção.</summary>
public sealed class UnconfiguredTurnstileVerifier(IHostEnvironment environment, ILogger<UnconfiguredTurnstileVerifier> log)
    : ITurnstileVerifier
{
    public Task<TurnstileResult> CheckAsync(string? token, string? ip, CancellationToken ct)
    {
        if (environment.IsDevelopment() || environment.IsEnvironment("Testing"))
            return Task.FromResult(TurnstileResult.Passed);
        log.LogError("Turnstile:SecretKey não configurada: cadastro e adesão recusados.");
        return Task.FromResult(TurnstileResult.Unavailable);
    }
}

public static class TurnstileSetup
{
    public static IServiceCollection AddTurnstile(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Turnstile");
        services.Configure<TurnstileOptions>(section);
        if (string.IsNullOrWhiteSpace(section["SecretKey"]))
            services.AddSingleton<ITurnstileVerifier, UnconfiguredTurnstileVerifier>();
        else
            services.AddHttpClient<ITurnstileVerifier, CloudflareTurnstileVerifier>(c => c.Timeout = TimeSpan.FromSeconds(10));
        return services;
    }
}
