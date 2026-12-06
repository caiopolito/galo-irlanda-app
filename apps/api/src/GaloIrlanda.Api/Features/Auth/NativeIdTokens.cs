using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Os endereços e as chaves de assinatura que cada provedor publica.</summary>
public interface IProviderKeys
{
    BaseConfigurationManager For(string provider);
}

/// <summary>Busca no próprio provedor, guarda e renova sozinho quando a chave muda.</summary>
public sealed class PublishedProviderKeys : IProviderKeys
{
    private readonly BaseConfigurationManager _google = Manager("https://accounts.google.com");
    private readonly BaseConfigurationManager _apple = Manager("https://appleid.apple.com");

    public BaseConfigurationManager For(string provider) => provider == ExternalProviders.Google ? _google : _apple;

    private static ConfigurationManager<OpenIdConnectConfiguration> Manager(string authority) =>
        new($"{authority}/.well-known/openid-configuration",
            new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever());
}

/// <summary>
/// Confere o <c>id_token</c> que o app obteve no aparelho (ADR 0040): assinatura e emissor do provedor,
/// audiência do app, validade e nonce. O app manda ao provedor o SHA-256 de um valor aleatório e à API o valor:
/// um token visto por aí não basta para entrar.
/// </summary>
public sealed class NativeIdTokens(
    IProviderKeys keys, IConfiguration configuration, TimeProvider clock, ILogger<NativeIdTokens> log)
{
    private static readonly TimeSpan Skew = TimeSpan.FromMinutes(2);

    /// <summary>Para quem o token do app é emitido: o cliente iOS do Google ou o App ID da Apple.</summary>
    public string? Audience(string provider) => provider switch
    {
        ExternalProviders.Google => configuration["Auth:Google:IosClientId"],
        ExternalProviders.Apple => configuration["Auth:Apple:AppId"],
        _ => null,
    };

    /// <summary><c>null</c> quando o token não serve.</summary>
    public async Task<JsonWebToken?> ValidateAsync(string provider, string idToken, string nonce)
    {
        var parameters = new TokenValidationParameters
        {
            // O emissor e as chaves saem do que o provedor publica.
            ConfigurationManager = keys.For(provider),
            // O Google também assina com o emissor sem "https://".
            ValidIssuers = provider == ExternalProviders.Google ? ["accounts.google.com"] : [],
            ValidAudience = Audience(provider),
            LifetimeValidator = (_, expires, _, _) => expires > clock.GetUtcNow().UtcDateTime - Skew,
        };
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, parameters);
        if (!result.IsValid)
        {
            log.LogWarning(result.Exception, "id_token do app recusado ({Provider})", provider);
            return null;
        }

        var token = (JsonWebToken)result.SecurityToken;
        var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(nonce)));
        if (!token.TryGetPayloadValue<string>("nonce", out var sent) || sent != expected)
        {
            log.LogWarning("id_token do app com outro nonce ({Provider})", provider);
            return null;
        }

        return token;
    }
}
