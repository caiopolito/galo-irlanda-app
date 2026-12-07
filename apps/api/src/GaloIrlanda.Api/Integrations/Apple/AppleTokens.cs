using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.IdentityModel.JsonWebTokens;

namespace GaloIrlanda.Api.Integrations.Apple;

/// <param name="Subject">O <c>sub</c> de quem deu o código.</param>
public sealed record AppleGrant(string RefreshToken, string Subject);

/// <summary>
/// Os tokens do <i>Sign in with Apple</i> (ADR 0041). O <c>clientId</c> é quem pediu a entrada: o Services ID
/// do site ou o App ID do app, e a revogação precisa ser feita com o mesmo. Nenhum método lança.
/// </summary>
public interface IAppleTokens
{
    /// <summary>Troca o código de autorização do app (vale 5 minutos) pelo refresh token.</summary>
    Task<AppleGrant?> RedeemAsync(string clientId, string authorizationCode, CancellationToken ct);

    Task RevokeAsync(string clientId, string refreshToken, CancellationToken ct);
}

public sealed class AppleTokens(
    HttpClient http, IConfiguration configuration, TimeProvider clock, ILogger<AppleTokens> log) : IAppleTokens
{
    private sealed record TokenResponse(
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("id_token")] string? IdToken);

    public async Task<AppleGrant?> RedeemAsync(string clientId, string authorizationCode, CancellationToken ct)
    {
        try
        {
            using var response = await PostAsync("token", clientId, new()
            {
                ["grant_type"] = "authorization_code",
                ["code"] = authorizationCode,
            }, ct);
            if (response is null) return null;
            var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);
            if (tokens is not { RefreshToken: { } refresh, IdToken: { } idToken }) return null;
            // Veio direto da Apple por TLS: basta ler.
            return new AppleGrant(refresh, new JsonWebToken(idToken).Subject);
        }
        catch (Exception e)
        {
            log.LogError(e, "Falha ao trocar o código da Apple");
            return null;
        }
    }

    public async Task RevokeAsync(string clientId, string refreshToken, CancellationToken ct)
    {
        try
        {
            using var response = await PostAsync("revoke", clientId, new()
            {
                ["token"] = refreshToken,
                ["token_type_hint"] = "refresh_token",
            }, ct);
        }
        catch (Exception e)
        {
            log.LogError(e, "Falha ao revogar o acesso na Apple");
        }
    }

    /// <summary><c>null</c> sem a chave configurada ou quando a Apple recusa.</summary>
    private async Task<HttpResponseMessage?> PostAsync(
        string endpoint, string clientId, Dictionary<string, string> form, CancellationToken ct)
    {
        var teamId = configuration["Auth:Apple:TeamId"];
        var keyId = configuration["Auth:Apple:KeyId"];
        var privateKey = configuration["Auth:Apple:PrivateKey"];
        if (string.IsNullOrEmpty(teamId) || string.IsNullOrEmpty(keyId) || string.IsNullOrEmpty(privateKey)) return null;

        form["client_id"] = clientId;
        form["client_secret"] = AppleClientSecret.Create(teamId, clientId, keyId, privateKey, clock.GetUtcNow());
        var response = await http.PostAsync(
            $"{AppleClientSecret.Audience}/auth/{endpoint}", new FormUrlEncodedContent(form), ct);
        if (response.IsSuccessStatusCode) return response;

        log.LogError("A Apple recusou /auth/{Endpoint}: {Status}", endpoint, (int)response.StatusCode);
        response.Dispose();
        return null;
    }
}
