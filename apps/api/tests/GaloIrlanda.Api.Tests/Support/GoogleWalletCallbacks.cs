using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GaloIrlanda.Api.Integrations.GoogleWallet;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Chave raiz de teste no lugar das chaves publicadas pelo Google.</summary>
public sealed class FakeGoogleWalletKeySource : IGoogleWalletKeySource
{
    public static ECDsa Root { get; } = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public Task<IReadOnlyList<GoogleRootKey>> GetRootKeysAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<GoogleRootKey>>([new GoogleRootKey(Convert.ToBase64String(Root.ExportSubjectPublicKeyInfo()), null)]);
}

/// <summary>
/// Monta avisos de salvar/remover passe assinados como o Google assina (ECv2SigningOnly): a raiz assina a chave
/// intermediária e a intermediária assina a mensagem. Reimplementado aqui de propósito, sem usar o código da API.
/// </summary>
public static class GoogleWalletCallbacks
{
    public static HttpRequestMessage Request(string body) => new(HttpMethod.Post, "/google-wallet/callback")
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    public static string Body(
        string eventType, string objectId, DateTimeOffset now, string? classId = null, ECDsa? root = null,
        DateTimeOffset? expiresAt = null, string issuer = ApiFactory.GoogleWalletIssuer)
    {
        using var intermediate = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var signedKey = JsonSerializer.Serialize(new
        {
            keyValue = Convert.ToBase64String(intermediate.ExportSubjectPublicKeyInfo()),
            keyExpiration = now.AddDays(1).ToUnixTimeMilliseconds().ToString(),
        });
        var keySignature = (root ?? FakeGoogleWalletKeySource.Root).SignData(
            Signed("GooglePayPasses", "ECv2SigningOnly", signedKey), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);

        var message = JsonSerializer.Serialize(new
        {
            classId = classId ?? $"{ApiFactory.GoogleWalletIssuer}.socio-galo-irlanda",
            objectId,
            expTimeMillis = (expiresAt ?? now.AddMinutes(5)).ToUnixTimeMilliseconds(),
            eventType,
            nonce = Guid.NewGuid().ToString(),
        });
        var signature = intermediate.SignData(
            Signed("GooglePayPasses", issuer, "ECv2SigningOnly", message), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);

        return JsonSerializer.Serialize(new
        {
            signature = Convert.ToBase64String(signature),
            intermediateSigningKey = new { signedKey, signatures = new[] { Convert.ToBase64String(keySignature) } },
            protocolVersion = "ECv2SigningOnly",
            signedMessage = message,
        });
    }

    private static byte[] Signed(params string[] parts) =>
        parts.SelectMany(part =>
        {
            var bytes = Encoding.UTF8.GetBytes(part);
            var length = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(length, bytes.Length);
            return length.Concat(bytes);
        }).ToArray();
}
