using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.AppleWallet;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Carteirinha no Apple Wallet (ADR 0037): o <c>.pkpass</c> que o iPhone abre direto do Safari. Mesmo QR e
/// mesmos dados do passe do Google (<see cref="MemberWallet"/>), no idioma da pessoa. Com
/// <c>AppleWallet:WebServiceUrl</c>, o iPhone se registra e o passe se atualiza (<see cref="AppleWalletUpdates"/>).
/// </summary>
public sealed class AppleWalletPass(
    MemberCard card, AppleWalletSigner signer, IOptions<AppleWalletOptions> options, IConfiguration configuration,
    IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector _tokens = dataProtection.CreateProtector("GaloIrlanda.AppleWalletPass");
    public const string ContentType = "application/vnd.apple.pkpass";

    /// <summary>Data de validade no fuso de Dublin (ADR 0009). Imagem sem tzdata: cai para UTC em vez de quebrar.</summary>
    private static readonly TimeZoneInfo Dublin =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Dublin", out var dublin) ? dublin : TimeZoneInfo.Utc;

    /// <summary>Ícone (notificações e tela de bloqueio) e logo, em 1x/2x/3x, gerados uma vez a partir da logo.</summary>
    private static readonly Lazy<IReadOnlyDictionary<string, byte[]>> Images = new(RenderImages);

    public bool IsEnabled => options.Value.IsConfigured;

    public string? PassTypeId => options.Value.PassTypeId;

    /// <summary>
    /// <c>authenticationToken</c> do passe: assinado como o QR, então não precisa ser guardado. Não muda com a
    /// reemissão: o passe salvo recebe o QR novo, como o do Google.
    /// </summary>
    public string AuthenticationToken(Guid userId) => _tokens.Protect(userId.ToString("N"));

    public bool IsValidToken(string token, Guid userId)
    {
        try
        {
            return _tokens.Unprotect(token) == userId.ToString("N");
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    /// <summary>O arquivo <c>.pkpass</c>: zip com pass.json, imagens, manifest.json (SHA-1 de cada arquivo) e a assinatura.</summary>
    public byte[] Build(Member member, MembershipState state, string language)
    {
        var files = new Dictionary<string, byte[]>(Images.Value)
        {
            ["pass.json"] = JsonSerializer.SerializeToUtf8Bytes(PassJson(member, state, language)),
        };
        var manifest = new JsonObject();
        foreach (var (name, content) in files)
            manifest[name] = Convert.ToHexStringLower(SHA1.HashData(content));
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest);
        files["manifest.json"] = manifestBytes;
        files["signature"] = signer.Sign(manifestBytes);

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                using var entry = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
                entry.Write(content);
            }
        }
        return stream.ToArray();
    }

    private JsonObject PassJson(Member member, MembershipState state, string language)
    {
        using var scope = Languages.Use(language);
        var number = member.MemberNumber.ToString("0000", CultureInfo.InvariantCulture);
        var url = card.VerificationUrl(card.Token(member));
        var (situation, ended) = Situation(state);
        var validUntil = state is { IsActive: true, CurrentPeriodEnd: { } end }
            ? TimeZoneInfo.ConvertTime(end, Dublin).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            : "—";
        var memberArea = $"{configuration["Site:PublicUrl"]}{Languages.Path(language, "/member")}";

        var pass = new JsonObject
        {
            ["formatVersion"] = 1,
            ["passTypeIdentifier"] = options.Value.PassTypeId,
            ["teamIdentifier"] = options.Value.TeamId,
            ["serialNumber"] = member.UserId.ToString("N"),
            ["organizationName"] = "Galo Irlanda",
            ["description"] = Texts.AppleWalletDescription,
            ["logoText"] = "Galo Irlanda",
            // Cores do layout (tokens bg, paper e muted): o Apple Wallet só aceita rgb().
            ["backgroundColor"] = "rgb(18, 17, 16)",
            ["foregroundColor"] = "rgb(244, 241, 234)",
            ["labelColor"] = "rgb(168, 163, 152)",
            ["barcodes"] = new JsonArray
            {
                new JsonObject
                {
                    ["format"] = "PKBarcodeFormatQR",
                    ["message"] = url,
                    ["messageEncoding"] = "iso-8859-1",
                    ["altText"] = Texts.WalletMemberNumberCode(number),
                },
            },
            ["generic"] = new JsonObject
            {
                ["headerFields"] = new JsonArray { Field("situacao", Texts.WalletFee, situation) },
                ["primaryFields"] = new JsonArray { Field("nome", Texts.CardPassenger, member.FullName) },
                ["secondaryFields"] = new JsonArray
                {
                    Field("numero", Texts.WalletMemberNumber, number),
                    Field("validade", Texts.CardValidUntil, validUntil),
                },
                ["auxiliaryFields"] = new JsonArray { Field("tarifa", Texts.CardPlan, MemberCard.PlanName(state.Interval)) },
                ["backFields"] = new JsonArray
                {
                    Field("area", Texts.WalletMemberArea, memberArea),
                    Field("aviso", Texts.WalletNotice, Texts.LegalNotice),
                },
            },
        };
        // Assinatura encerrada: o passe vai para os vencidos do Wallet (como o EXPIRED do Google).
        if (ended) pass["voided"] = true;
        if (options.Value.WebServiceUrl is { Length: > 0 } webService)
        {
            pass["webServiceURL"] = webService;
            pass["authenticationToken"] = AuthenticationToken(member.UserId);
        }
        return pass;
    }

    private static (string Text, bool Ended) Situation(MembershipState state) => state switch
    {
        { IsActive: true } => (Texts.WalletUpToDate, false),
        { Status: "canceled" or "incomplete_expired" or "none" } => (Texts.WalletEnded, true),
        _ => (Texts.WalletPending, false),
    };

    private static JsonObject Field(string key, string label, string value) => new()
    {
        ["key"] = key, ["label"] = label, ["value"] = value,
    };

    private static Dictionary<string, byte[]> RenderImages()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("AppleWallet.logo-512.png", StringComparison.Ordinal));
        using var source = SKBitmap.Decode(assembly.GetManifestResourceStream(name)!);

        var images = new Dictionary<string, byte[]>();
        // Tamanhos da Apple: ícone 29 pt; logo com até 50 pt de altura (a logo é quadrada).
        foreach (var (suffix, scale) in new[] { ("", 1), ("@2x", 2), ("@3x", 3) })
        {
            images[$"icon{suffix}.png"] = Png(source, 29 * scale);
            images[$"logo{suffix}.png"] = Png(source, 50 * scale);
        }
        return images;
    }

    private static byte[] Png(SKBitmap source, int size)
    {
        using var resized = source.Resize(new SKImageInfo(size, size), new SKSamplingOptions(SKCubicResampler.Mitchell));
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
