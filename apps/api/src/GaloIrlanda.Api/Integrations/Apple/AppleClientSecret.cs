using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GaloIrlanda.Api.Integrations.Apple;

/// <summary>
/// A Apple não dá um "client secret" fixo: é um JWT ES256 assinado com a chave <c>.p8</c> de "Sign in with
/// Apple". Feito na hora de trocar o código, com validade curta.
/// </summary>
public static class AppleClientSecret
{
    public const string Audience = "https://appleid.apple.com";

    /// <param name="privateKey">Conteúdo do <c>.p8</c> (PEM) ou o arquivo inteiro em base64.</param>
    public static string Create(string teamId, string serviceId, string keyId, string privateKey, DateTimeOffset now)
    {
        var pem = privateKey.Contains("BEGIN", StringComparison.Ordinal)
            ? privateKey
            : Encoding.ASCII.GetString(Convert.FromBase64String(privateKey));
        using var key = ECDsa.Create();
        key.ImportFromPem(pem);

        // Sem cache de provedor: a chave é descartada no fim deste método.
        var signingKey = new ECDsaSecurityKey(key)
        {
            KeyId = keyId,
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false },
        };
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = teamId,
            Audience = Audience,
            Claims = new Dictionary<string, object> { ["sub"] = serviceId },
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.AddMinutes(5).UtcDateTime,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.EcdsaSha256),
        });
    }
}
