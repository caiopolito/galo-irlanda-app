using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.GoogleWallet;

/// <summary>Aviso do Google de que um passe foi salvo (<c>save</c>) ou removido (<c>del</c>) da carteira de alguém.</summary>
public sealed record GoogleWalletCallback(string ClassId, string ObjectId, string EventType, string Nonce);

/// <summary>Chave raiz do Google para assinar os avisos (ECDSA P-256, SubjectPublicKeyInfo em base64).</summary>
public sealed record GoogleRootKey(string KeyValue, DateTimeOffset? ExpiresAt);

/// <summary>Chaves raiz publicadas pelo Google. Interface para os testes usarem chaves próprias.</summary>
public interface IGoogleWalletKeySource
{
    Task<IReadOnlyList<GoogleRootKey>> GetRootKeysAsync(CancellationToken ct);
}

/// <summary>Busca as chaves em https://pay.google.com/gp/m/issuer/keys e guarda por algumas horas.</summary>
public sealed class GoogleWalletKeySource(HttpClient http, IMemoryCache cache) : IGoogleWalletKeySource
{
    private const string KeysUrl = "https://pay.google.com/gp/m/issuer/keys";
    private static readonly object CacheKey = new();

    public async Task<IReadOnlyList<GoogleRootKey>> GetRootKeysAsync(CancellationToken ct) =>
        await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            var response = await http.GetFromJsonAsync<KeysResponse>(KeysUrl, GoogleWalletCallbackVerifier.Json, ct);
            return (IReadOnlyList<GoogleRootKey>)(response?.Keys ?? [])
                .Where(k => k.ProtocolVersion == GoogleWalletCallbackVerifier.Protocol && !string.IsNullOrEmpty(k.KeyValue))
                .Select(k => new GoogleRootKey(k.KeyValue!, GoogleWalletCallbackVerifier.FromMillis(k.KeyExpiration)))
                .ToList();
        }) ?? [];

    private sealed record KeysResponse(IReadOnlyList<RootKeyJson>? Keys);

    private sealed record RootKeyJson(string? KeyValue, string? ProtocolVersion, string? KeyExpiration);
}

/// <summary>
/// Confere a assinatura dos avisos de salvar/remover passe (protocolo ECv2SigningOnly, o mesmo que o
/// <c>PaymentMethodTokenRecipient</c> do Tink verifica — o Tink não tem versão oficial para .NET):
/// 1. a chave intermediária precisa estar assinada por uma chave raiz do Google ainda válida;
/// 2. a intermediária não pode ter vencido;
/// 3. a mensagem precisa estar assinada pela intermediária, para o nosso emissor;
/// 4. a mensagem não pode ter vencido e precisa ser da nossa classe.
/// </summary>
public sealed class GoogleWalletCallbackVerifier(
    IGoogleWalletKeySource keys, IOptions<GoogleWalletOptions> options, TimeProvider clock)
{
    public const string Protocol = "ECv2SigningOnly";
    public const string SenderId = "GooglePayPasses";

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <returns>O aviso, se tudo confere; <c>null</c> se a assinatura, a validade ou a classe não batem.</returns>
    public async Task<GoogleWalletCallback?> VerifyAsync(string body, CancellationToken ct)
    {
        Envelope? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<Envelope>(body, Json);
        }
        catch (JsonException)
        {
            return null;
        }

        if (envelope is not { ProtocolVersion: Protocol, Signature: { } signature, SignedMessage: { } signedMessage,
                IntermediateSigningKey: { SignedKey: { } signedKey, Signatures: { Count: > 0 } keySignatures } })
            return null;

        var now = clock.GetUtcNow();
        var issuer = options.Value.IssuerId;
        if (string.IsNullOrEmpty(issuer)) return null;

        // 1. Intermediária assinada por uma raiz válida.
        var rootKeys = (await keys.GetRootKeysAsync(ct)).Where(k => k.ExpiresAt is null || k.ExpiresAt > now).ToList();
        var signedKeyBytes = SignedBytes(SenderId, Protocol, signedKey);
        if (!keySignatures.Any(s => rootKeys.Any(root => Verify(root.KeyValue, signedKeyBytes, s)))) return null;

        // 2. Intermediária dentro da validade.
        IntermediateKey? intermediate;
        try
        {
            intermediate = JsonSerializer.Deserialize<IntermediateKey>(signedKey, Json);
        }
        catch (JsonException)
        {
            return null;
        }
        if (intermediate is not { KeyValue: { } intermediateKey, KeyExpiration: var keyExpiration }
            || FromMillis(keyExpiration) is not { } keyExpiresAt || keyExpiresAt <= now)
            return null;

        // 3. Mensagem assinada pela intermediária, endereçada ao nosso emissor.
        if (!Verify(intermediateKey, SignedBytes(SenderId, issuer, Protocol, signedMessage), signature)) return null;

        // 4. Mensagem dentro da validade e da nossa classe.
        Message? message;
        try
        {
            message = JsonSerializer.Deserialize<Message>(signedMessage, Json);
        }
        catch (JsonException)
        {
            return null;
        }
        if (message is not { ClassId: { } classId, ObjectId: { } objectId, EventType: { } eventType, ExpTimeMillis: { } exp, Nonce: var nonce }
            || eventType is not ("save" or "del")
            || DateTimeOffset.FromUnixTimeMilliseconds(exp) <= now
            || classId != options.Value.ClassId)
            return null;

        return new GoogleWalletCallback(classId, objectId, eventType, nonce ?? "");
    }

    /// <summary>Cada parte em UTF-8 precedida do tamanho em 4 bytes little-endian (formato do Google Pay).</summary>
    private static byte[] SignedBytes(params string[] parts)
    {
        using var buffer = new MemoryStream();
        Span<byte> length = stackalloc byte[4];
        foreach (var part in parts)
        {
            var bytes = Encoding.UTF8.GetBytes(part);
            BinaryPrimitives.WriteInt32LittleEndian(length, bytes.Length);
            buffer.Write(length);
            buffer.Write(bytes);
        }
        return buffer.ToArray();
    }

    private static bool Verify(string publicKeyBase64, byte[] data, string signatureBase64)
    {
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);
            return key.VerifyData(data, Convert.FromBase64String(signatureBase64), HashAlgorithmName.SHA256,
                DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    internal static DateTimeOffset? FromMillis(string? millis) =>
        long.TryParse(millis, out var value) ? DateTimeOffset.FromUnixTimeMilliseconds(value) : null;

    private sealed record Envelope(
        string? Signature, SignedIntermediateKey? IntermediateSigningKey, string? ProtocolVersion, string? SignedMessage);

    private sealed record SignedIntermediateKey(string? SignedKey, IReadOnlyList<string>? Signatures);

    private sealed record IntermediateKey(string? KeyValue, string? KeyExpiration);

    private sealed record Message(string? ClassId, string? ObjectId, long? ExpTimeMillis, string? EventType, string? Nonce);
}
