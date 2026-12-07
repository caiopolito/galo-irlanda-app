using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>
/// Um "Google" ou "Apple" de mentira: responde à troca do código com um id_token assinado por ele, com o
/// nonce do pedido de entrada e as claims que o teste quiser.
/// </summary>
public sealed class FakeIdentityProvider(string issuer, string clientId) : HttpMessageHandler
{
    private readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "teste" };

    public Dictionary<string, object> Claims { get; set; } = [];
    public string Nonce { get; set; } = "";
    public string? RefreshToken { get; set; }
    /// <summary>O formulário da última troca de código.</summary>
    public Dictionary<string, string> TokenRequest { get; private set; } = [];

    public OpenIdConnectConfiguration Configuration => new()
    {
        Issuer = issuer,
        AuthorizationEndpoint = $"{issuer}/authorize",
        TokenEndpoint = $"{issuer}/token",
        SigningKeys = { _key },
    };

    /// <summary>O token que o app obtém no aparelho, assinado por este provedor.</summary>
    public string IdToken(
        string audience, DateTimeOffset now, Dictionary<string, object> claims, string? signedAs = null,
        SecurityKey? key = null) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = signedAs ?? issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.UtcDateTime.AddMinutes(10),
            SigningCredentials = new SigningCredentials(key ?? _key, SecurityAlgorithms.RsaSha256),
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var form = await request.Content!.ReadAsStringAsync(ct);
        TokenRequest = QueryHelpers.ParseQuery(form).ToDictionary(p => p.Key, p => p.Value.ToString());
        var claims = new Dictionary<string, object>(Claims) { ["nonce"] = Nonce };
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = clientId,
            Claims = claims,
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.RsaSha256),
        });
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { access_token = "acesso", refresh_token = RefreshToken, token_type = "Bearer", id_token = token }),
        };
    }
}
