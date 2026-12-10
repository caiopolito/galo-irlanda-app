using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.AppStore;

/// <summary>Os produtos de assinatura no App Store Connect (ADR 0044). Nada aqui é segredo.</summary>
public sealed class AppStoreOptions
{
    public string BundleId { get; set; } = "";
    public string MonthlyProductId { get; set; } = "";
    public string YearlyProductId { get; set; } = "";

    /// <summary>
    /// Compra de teste (TestFlight e a própria revisão da Apple) chega assinada como "Sandbox", inclusive na
    /// produção; recusá-la reprova o app.
    /// </summary>
    public bool AllowSandbox { get; set; } = true;

    public bool Accepts(AppStoreTransaction transaction) =>
        transaction.BundleId == BundleId && Accepts(transaction.Environment)
        && (transaction.ProductId == MonthlyProductId || transaction.ProductId == YearlyProductId)
        && transaction is { OriginalTransactionId.Length: > 0, ExpiresDate: not null, SignedDate: not null };

    private bool Accepts(string? environment) => environment == "Production" || (AllowSandbox && environment == "Sandbox");
}

/// <summary>Datas em milissegundos desde 1970, como a Apple manda.</summary>
public sealed record AppStoreTransaction(
    string? OriginalTransactionId, string? ProductId, string? BundleId, string? Environment, long? ExpiresDate,
    long? RevocationDate, long? SignedDate, string? AppAccountToken);

public sealed record AppStoreRenewal(int? AutoRenewStatus, bool? IsInBillingRetryPeriod);

public sealed record AppStoreNotificationData(string? SignedTransactionInfo, string? SignedRenewalInfo);

public sealed record AppStoreNotification(string? NotificationType, long? SignedDate, AppStoreNotificationData? Data);

/// <summary>A raiz em que confiamos: a "Apple Root CA - G3". Os testes trocam pela deles.</summary>
public sealed record AppStoreTrust(X509Certificate2 Root);

/// <summary>
/// Confere o que a Apple assina (JWS): a cadeia de certificados do cabeçalho tem que chegar à raiz da Apple, os
/// certificados têm que ser os da App Store e a assinatura tem que bater. Sem chamada nem chave nossa.
/// </summary>
public sealed class AppStoreSignedData(AppStoreTrust trust, TimeProvider clock)
{
    // Extensões que a Apple põe só nos certificados que assinam compras (as mesmas conferidas pela biblioteca dela).
    public const string LeafOid = "1.2.840.113635.100.6.11.1";
    public const string IntermediateOid = "1.2.840.113635.100.6.2.1";

    private sealed record Header(string? Alg, IReadOnlyList<string>? X5c);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary><c>null</c> quando não foi a Apple que assinou ou o conteúdo não se lê.</summary>
    public T? Read<T>(string? signed) where T : class
    {
        var parts = signed?.Split('.');
        if (parts is not { Length: 3 }) return null;
        try
        {
            var header = JsonSerializer.Deserialize<Header>(Base64Url.DecodeFromChars(parts[0]), Json);
            if (header is not { Alg: "ES256", X5c.Count: 3 }) return null;

            using var leaf = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(header.X5c[0]));
            using var intermediate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(header.X5c[1]));
            if (!Trusted(leaf, intermediate)) return null;

            using var key = leaf.GetECDsaPublicKey();
            var content = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
            if (key?.VerifyData(content, Base64Url.DecodeFromChars(parts[2]), HashAlgorithmName.SHA256) != true)
                return null;

            return JsonSerializer.Deserialize<T>(Base64Url.DecodeFromChars(parts[1]), Json);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or CryptographicException)
        {
            return null;
        }
    }

    // A raiz que vem no cabeçalho é ignorada: vale só a nossa.
    private bool Trusted(X509Certificate2 leaf, X509Certificate2 intermediate)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(trust.Root);
        chain.ChainPolicy.ExtraStore.Add(intermediate);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        chain.ChainPolicy.VerificationTime = clock.GetUtcNow().UtcDateTime;

        return chain.Build(leaf)
            && chain.ChainElements.Count == 3
            && chain.ChainElements[1].Certificate.Thumbprint == intermediate.Thumbprint
            && leaf.Extensions[LeafOid] is not null
            && intermediate.Extensions[IntermediateOid] is not null;
    }
}

public static class AppStoreSetup
{
    private const string RootResource = "AppleRootCA-G3.cer";

    public static IServiceCollection AddAppStore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AppStoreOptions>(configuration.GetSection("AppStore"));
        services.AddSingleton(_ => new AppStoreTrust(LoadRoot()));
        return services.AddSingleton<AppStoreSignedData>();
    }

    private static X509Certificate2 LoadRoot()
    {
        var assembly = typeof(AppStoreSetup).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(RootResource, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return X509CertificateLoader.LoadCertificate(memory.ToArray());
    }
}
