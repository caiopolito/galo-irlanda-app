using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.GoogleWallet;

/// <summary>Google Wallet API (ADR 0011). Conta de emissor no Google Pay &amp; Wallet Console + conta de serviço do Google Cloud.</summary>
public sealed class GoogleWalletOptions
{
    /// <summary>Issuer ID do Google Pay &amp; Wallet Console (só números).</summary>
    public string? IssuerId { get; set; }

    /// <summary>E-mail da conta de serviço do Google Cloud autorizada no emissor (client_email do JSON).</summary>
    public string? ServiceAccountEmail { get; set; }

    /// <summary>Chave privada PEM da conta de serviço (private_key do JSON). Aceita as quebras de linha escapadas ("\n").</summary>
    public string? PrivateKey { get; set; }

    /// <summary>Sufixo da classe do passe: a classe é <c>{IssuerId}.{ClassSuffix}</c>.</summary>
    public string ClassSuffix { get; set; } = "socio-galo-irlanda";

    /// <summary>Logo do passe. O Google baixa a imagem, então precisa ser HTTPS público. Padrão: {Site:PublicUrl}/logo-512.png.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Endereço público que recebe os avisos do Google quando o sócio salva ou remove o passe
    /// (ex.: https://api.galoirlanda.com/google-wallet/callback). Vazio: sem avisos.
    /// </summary>
    public string? CallbackUrl { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrEmpty(IssuerId) && !string.IsNullOrEmpty(ServiceAccountEmail) && !string.IsNullOrEmpty(PrivateKey);

    public string ClassId => $"{IssuerId}.{ClassSuffix}";
}

/// <summary>
/// Assina JWTs (RS256) com a chave da conta de serviço: o link "Adicionar ao Google Wallet" e o token
/// de acesso à API REST (guardado em memória até perto de vencer).
/// </summary>
public sealed class GoogleWalletSigner(IOptions<GoogleWalletOptions> options, TimeProvider clock) : IDisposable
{
    public const string SaveUrlPrefix = "https://pay.google.com/gp/v/save/";
    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private const string Scope = "https://www.googleapis.com/auth/wallet_object.issuer";

    private readonly Lock _keyLock = new();
    private RSA? _key;

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private (string Value, DateTimeOffset ExpiresAt)? _token;

    /// <summary>Link que abre o Google Wallet com a classe e o passe dentro do JWT (o Google cria os dois se ainda não existirem).</summary>
    public string SaveUrl(JsonObject genericClass, JsonObject genericObject) =>
        SaveUrlPrefix + Sign(new JsonObject
        {
            ["iss"] = options.Value.ServiceAccountEmail,
            ["aud"] = "google",
            ["typ"] = "savetowallet",
            ["iat"] = clock.GetUtcNow().ToUnixTimeSeconds(),
            ["payload"] = new JsonObject
            {
                ["genericClasses"] = new JsonArray { genericClass },
                ["genericObjects"] = new JsonArray { genericObject },
            },
        });

    public async Task<string> AccessTokenAsync(HttpClient http, CancellationToken ct)
    {
        await _tokenLock.WaitAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            if (_token is { } cached && cached.ExpiresAt > now.AddMinutes(5)) return cached.Value;

            var assertion = Sign(new JsonObject
            {
                ["iss"] = options.Value.ServiceAccountEmail,
                ["scope"] = Scope,
                ["aud"] = TokenUrl,
                ["iat"] = now.ToUnixTimeSeconds(),
                ["exp"] = now.AddHours(1).ToUnixTimeSeconds(),
            });
            using var response = await http.PostAsync(TokenUrl, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion,
            }), ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<JsonObject>(ct)
                ?? throw new HttpRequestException("Resposta vazia do Google ao pedir o token.");
            var token = (string?)body["access_token"] ?? throw new HttpRequestException("Google não devolveu access_token.");
            _token = (token, now.AddSeconds((int?)body["expires_in"] ?? 3600));
            return token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private string Sign(JsonObject claims)
    {
        var header = Base64Url.EncodeToString("""{"alg":"RS256","typ":"JWT"}"""u8);
        var payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(claims.ToJsonString()));
        var signature = Key().SignData(
            Encoding.ASCII.GetBytes($"{header}.{payload}"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{header}.{payload}.{Base64Url.EncodeToString(signature)}";
    }

    private RSA Key()
    {
        lock (_keyLock)
        {
            if (_key is not null) return _key;
            var rsa = RSA.Create();
            rsa.ImportFromPem(options.Value.PrivateKey!.Replace("\\n", "\n"));
            return _key = rsa;
        }
    }

    public void Dispose()
    {
        _key?.Dispose();
        _tokenLock.Dispose();
    }
}

/// <summary>Chamadas à API REST do Google Wallet. Interface para os testes não falarem com o Google.</summary>
public interface IGoogleWalletApi
{
    /// <summary>Atualiza um passe genérico. <c>false</c> se ele não existe (o sócio ainda não salvou no Wallet).</summary>
    Task<bool> PatchGenericObjectAsync(string objectId, JsonObject genericObject, CancellationToken ct);

    /// <summary>Cria a classe do passe ou atualiza a existente (ex.: o endereço dos avisos de salvar/remover).</summary>
    Task UpsertGenericClassAsync(string classId, JsonObject genericClass, CancellationToken ct);
}

public sealed class GoogleWalletApi(HttpClient http, GoogleWalletSigner signer) : IGoogleWalletApi
{
    private const string BaseUrl = "https://walletobjects.googleapis.com/walletobjects/v1";

    public async Task<bool> PatchGenericObjectAsync(string objectId, JsonObject genericObject, CancellationToken ct)
    {
        var token = await signer.AccessTokenAsync(http, ct);
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"{BaseUrl}/genericObject/{Uri.EscapeDataString(objectId)}")
        {
            Content = JsonContent.Create(genericObject),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task UpsertGenericClassAsync(string classId, JsonObject genericClass, CancellationToken ct)
    {
        var token = await signer.AccessTokenAsync(http, ct);

        // A classe normalmente já existe (o primeiro "Adicionar" a criou): PATCH; se não existir, insere.
        using (var patch = new HttpRequestMessage(HttpMethod.Patch, $"{BaseUrl}/genericClass/{Uri.EscapeDataString(classId)}")
        {
            Content = JsonContent.Create(genericClass),
        })
        {
            patch.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(patch, ct);
            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                response.EnsureSuccessStatusCode();
                return;
            }
        }

        using var insert = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/genericClass")
        {
            Content = JsonContent.Create(genericClass),
        };
        insert.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var inserted = await http.SendAsync(insert, ct);
        inserted.EnsureSuccessStatusCode();
    }
}

public static class GoogleWalletSetup
{
    public static IServiceCollection AddGoogleWallet(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GoogleWalletOptions>(configuration.GetSection("GoogleWallet"));
        services.AddSingleton<GoogleWalletSigner>();
        services.AddHttpClient<IGoogleWalletApi, GoogleWalletApi>();
        services.AddMemoryCache();
        services.AddHttpClient<IGoogleWalletKeySource, GoogleWalletKeySource>();
        services.AddTransient<GoogleWalletCallbackVerifier>();
        return services;
    }
}
