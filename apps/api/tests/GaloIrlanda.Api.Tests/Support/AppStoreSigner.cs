using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using GaloIrlanda.Api.Integrations.AppStore;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Assina como a App Store, com uma cadeia de teste do mesmo formato (raiz → intermediário → folha).</summary>
public sealed class AppStoreSigner
{
    private static readonly DateTimeOffset From = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Until = new(2045, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A cadeia em que a API confia nos testes.</summary>
    public static readonly AppStoreSigner Apple = new();

    private readonly ECDsa _leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly X509Certificate2 _intermediate;
    private readonly X509Certificate2 _leaf;

    public X509Certificate2 Root { get; }

    public AppStoreSigner()
    {
        using var rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var root = Request("CN=Raiz de teste", rootKey, authority: true, oid: null);
        Root = root.CreateSelfSigned(From, Until);

        using var intermediateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var issued = Request("CN=Intermediário de teste", intermediateKey, true, AppStoreSignedData.IntermediateOid)
            .Create(Root, From, Until, [1]);
        _intermediate = issued.CopyWithPrivateKey(intermediateKey);
        _leaf = Request("CN=Folha de teste", _leafKey, false, AppStoreSignedData.LeafOid)
            .Create(_intermediate, From, Until, [2]);
    }

    public string Sign(object payload)
    {
        var header = new
        {
            alg = "ES256",
            x5c = new[] { _leaf, _intermediate, Root }.Select(c => Convert.ToBase64String(c.RawData)),
        };
        var content = $"{Encode(header)}.{Encode(payload)}";
        var signature = _leafKey.SignData(Encoding.ASCII.GetBytes(content), HashAlgorithmName.SHA256);
        return $"{content}.{Base64Url.EncodeToString(signature)}";
    }

    private static string Encode(object value) =>
        Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(value, JsonSerializerOptions.Web));

    private static CertificateRequest Request(string name, ECDsa key, bool authority, string? oid)
    {
        var request = new CertificateRequest(name, key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(authority, false, 0, true));
        // DER de NULL: o que importa é a extensão existir.
        if (oid is not null) request.CertificateExtensions.Add(new X509Extension(oid, [0x05, 0x00], false));
        return request;
    }
}
