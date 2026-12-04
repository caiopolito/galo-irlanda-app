using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.AppleWallet;

/// <summary>
/// Apple Wallet (ADR 0037). Pass Type ID e certificado criados no portal do Apple Developer Program;
/// passo a passo em <c>docs/integracoes/apple-wallet.md</c>.
/// </summary>
public sealed class AppleWalletOptions
{
    /// <summary>Pass Type ID registrado na Apple (ex.: <c>pass.com.galoirlanda.card</c>).</summary>
    public string? PassTypeId { get; set; }

    /// <summary>Team ID da conta da Apple (10 caracteres). Não é segredo.</summary>
    public string? TeamId { get; set; }

    /// <summary>Certificado do Pass Type ID com a chave privada: o <c>.p12</c> em base64. Segredo.</summary>
    public string? Certificate { get; set; }

    /// <summary>Senha do <c>.p12</c>. Segredo.</summary>
    public string? CertificatePassword { get; set; }

    /// <summary>
    /// Certificado intermediário da Apple (WWDR G4) em base64. Vazio: o arquivo embutido
    /// (<c>Assets/AppleWallet/AppleWWDRCAG4.cer</c>). Os testes usam o seu.
    /// </summary>
    public string? WwdrCertificate { get; set; }

    /// <summary>
    /// Endereço do web service do PassKit (<c>https://.../apple-wallet</c>): com ele, o passe se atualiza sozinho.
    /// A Apple só aceita HTTPS; vazio (desenvolvimento), o passe sai estático.
    /// </summary>
    public string? WebServiceUrl { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrEmpty(PassTypeId) && !string.IsNullOrEmpty(TeamId) && !string.IsNullOrEmpty(Certificate);
}

/// <summary>
/// Assina o <c>manifest.json</c> do passe: PKCS #7 destacado, com o certificado do Pass Type ID, o intermediário
/// da Apple e a hora da assinatura (é o que o iPhone confere antes de aceitar o passe).
/// </summary>
public sealed class AppleWalletSigner(IOptions<AppleWalletOptions> options, TimeProvider clock) : IDisposable
{
    private const string WwdrResource = "AppleWWDRCAG4.cer";
    private static readonly Oid Sha256 = new("2.16.840.1.101.3.4.2.1");

    private readonly Lock _lock = new();
    private (X509Certificate2 Pass, X509Certificate2 Wwdr)? _certificates;

    public byte[] Sign(byte[] manifest)
    {
        var (pass, wwdr) = Certificates();
        var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, pass)
        {
            DigestAlgorithm = Sha256,
            IncludeOption = X509IncludeOption.EndCertOnly,
        };
        signer.Certificates.Add(wwdr);
        signer.SignedAttributes.Add(new Pkcs9SigningTime(clock.GetUtcNow().UtcDateTime));

        var cms = new SignedCms(new ContentInfo(manifest), detached: true);
        cms.ComputeSignature(signer);
        return cms.Encode();
    }

    /// <summary>Certificado do Pass Type ID e intermediário, carregados uma vez; o APNs usa os mesmos.</summary>
    public (X509Certificate2 Pass, X509Certificate2 Wwdr) Certificates()
    {
        lock (_lock)
        {
            if (_certificates is { } loaded) return loaded;
            var value = options.Value;
            // No Linux (Fly) a chave efêmera evita gravá-la em disco; macOS não a aceita, e no Windows o TLS não a usa.
            var flags = OperatingSystem.IsLinux() ? X509KeyStorageFlags.EphemeralKeySet : X509KeyStorageFlags.DefaultKeySet;
            var pass = X509CertificateLoader.LoadPkcs12(
                Convert.FromBase64String(value.Certificate!), value.CertificatePassword, flags);
            if (!pass.HasPrivateKey)
                throw new CryptographicException("O .p12 do Apple Wallet não tem a chave privada: exporte de novo pelo Keychain.");

            var wwdr = X509CertificateLoader.LoadCertificate(string.IsNullOrEmpty(value.WwdrCertificate)
                ? EmbeddedWwdr()
                : Convert.FromBase64String(value.WwdrCertificate));
            _certificates = (pass, wwdr);
            return (pass, wwdr);
        }
    }

    private static byte[] EmbeddedWwdr()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().SingleOrDefault(n => n.EndsWith(WwdrResource, StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                $"Falta o certificado intermediário da Apple ({WwdrResource}) em Assets/AppleWallet ou AppleWallet:WwdrCertificate.");
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    public void Dispose()
    {
        _certificates?.Pass.Dispose();
        _certificates?.Wwdr.Dispose();
    }
}

public static class AppleWalletSetup
{
    public static IServiceCollection AddAppleWallet(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AppleWalletOptions>(configuration.GetSection("AppleWallet"));
        services.AddSingleton<AppleWalletSigner>();
        services.AddSingleton<IApplePushSender, ApplePushSender>();
        return services;
    }
}
