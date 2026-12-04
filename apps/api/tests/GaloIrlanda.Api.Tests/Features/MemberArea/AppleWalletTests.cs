using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.MemberArea;

/// <summary>Carteirinha no Apple Wallet: .pkpass assinado com o mesmo QR da carteirinha (ADR 0037).</summary>
public sealed class AppleWalletTests(ApiFactory api) : IAsyncLifetime
{
    private const string Url = "/api/member/card/apple-wallet";

    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Member_gets_a_signed_pass_with_the_card_qr()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        var card = await member.GetFromJsonAsync<GetMemberCard.Response>("/api/member/card", Json.Options, Ct);
        Assert.True(card!.AppleWallet);

        using var response = await member.GetAsync(Url, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.apple.pkpass", response.Content.Headers.ContentType?.MediaType);
        // Sem nome de arquivo: o Safari abre o passe em vez de baixar.
        Assert.Null(response.Content.Headers.ContentDisposition);

        var files = await UnzipAsync(response);
        var pass = JsonNode.Parse(files["pass.json"])!;
        Assert.Equal(ApiFactory.AppleWalletPassTypeId, (string?)pass["passTypeIdentifier"]);
        Assert.Equal(ApiFactory.AppleWalletTeamId, (string?)pass["teamIdentifier"]);
        Assert.Equal(userId.ToString("N"), (string?)pass["serialNumber"]);
        Assert.Equal("Maria da Silva", Field(pass, "primaryFields", "nome"));
        Assert.Equal("Em dia", Field(pass, "headerFields", "situacao"));
        Assert.Equal("Mensal", Field(pass, "auxiliaryFields", "tarifa"));
        Assert.Null(pass["voided"]);

        var qr = pass["barcodes"]![0]!;
        Assert.Equal("PKBarcodeFormatQR", (string?)qr["format"]);
        // Mesmo QR da carteirinha: aponta para a verificação em inglês e vale no pub (o token muda a cada emissão).
        Assert.StartsWith("https://site.teste/en/card/", (string?)qr["message"]);
        Assert.True(await IsValidCardAsync((string)qr["message"]!));

        Assert.Contains("icon@2x.png", files.Keys);
        Assert.Contains("logo@2x.png", files.Keys);
    }

    [Fact]
    public async Task Manifest_covers_every_file_and_is_signed_with_the_pass_certificate()
    {
        var (member, _) = await api.CreateMemberClientAsync();
        using var response = await member.GetAsync(Url, Ct);
        var files = await UnzipAsync(response);

        var manifest = JsonNode.Parse(files["manifest.json"])!.AsObject();
        var signed = files.Keys.Except(["manifest.json", "signature"]).Order().ToList();
        Assert.Equal(signed, manifest.Select(p => p.Key).Order().ToList());
        foreach (var name in signed)
            Assert.Equal(Convert.ToHexStringLower(SHA1.HashData(files[name])), (string?)manifest[name]);

        var cms = new SignedCms(new ContentInfo(files["manifest.json"]), detached: true);
        cms.Decode(files["signature"]);
        cms.CheckSignature(verifySignatureOnly: true);
        var signer = Assert.Single(cms.SignerInfos.Cast<SignerInfo>());
        Assert.Equal(ApiFactory.AppleWalletCertificates.Pass.Thumbprint, signer.Certificate!.Thumbprint);
        // O iPhone exige o intermediário da Apple dentro da assinatura.
        Assert.Contains(cms.Certificates.Cast<System.Security.Cryptography.X509Certificates.X509Certificate2>(), c => c.Thumbprint == ApiFactory.AppleWalletCertificates.Wwdr.Thumbprint);
    }

    [Fact]
    public async Task Pass_follows_the_member_language()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        await using (var db = api.CreateDbContext())
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.Locale, "en"), Ct);

        using var response = await member.GetAsync(Url, Ct);
        var pass = JsonNode.Parse((await UnzipAsync(response))["pass.json"])!;

        Assert.Equal("Up to date", Field(pass, "headerFields", "situacao"));
        Assert.Equal("Passenger", Label(pass, "primaryFields", "nome"));
    }

    [Fact]
    public async Task Ended_membership_voids_the_pass()
    {
        var (member, userId) = await api.CreateMemberClientAsync();
        await using (var db = api.CreateDbContext())
            await db.Subscriptions.Where(s => s.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "canceled"), Ct);

        using var response = await member.GetAsync(Url, Ct);
        var pass = JsonNode.Parse((await UnzipAsync(response))["pass.json"])!;

        Assert.True((bool?)pass["voided"]);
        Assert.Equal("Encerrada", Field(pass, "headerFields", "situacao"));
    }

    [Fact]
    public async Task Only_members_get_a_pass()
    {
        var anonymous = await api.CreateClientAsAsync(null);
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.GetAsync(Url, Ct)).StatusCode);
    }

    [Fact]
    public async Task Without_a_certificate_the_button_waits_and_the_pass_is_unavailable()
    {
        await using var unconfigured = api.WithWebHostBuilder(b => b.UseSetting("AppleWallet:Certificate", ""));
        var (member, _) = await api.CreateMemberClientAsync();
        var client = unconfigured.CreateClient();
        foreach (var (name, value) in member.DefaultRequestHeaders) client.DefaultRequestHeaders.Add(name, value);

        var card = await client.GetFromJsonAsync<GetMemberCard.Response>("/api/member/card", Json.Options, Ct);
        Assert.False(card!.AppleWallet);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(Url, Ct)).StatusCode);
    }

    [Fact]
    public void The_apple_intermediate_certificate_ships_with_the_api()
    {
        // Os outros testes usam uma "Apple" de teste; em produção vale o arquivo embutido.
        var assembly = typeof(AppleWalletPass).Assembly;
        var name = Assert.Single(assembly.GetManifestResourceNames(), n => n.EndsWith("AppleWWDRCAG4.cer", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        using var wwdr = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadCertificate(memory.ToArray());

        Assert.Contains("Apple Worldwide Developer Relations", wwdr.Subject);
        Assert.Contains("OU=G4", wwdr.Subject);
        Assert.Contains("CN=Apple Root CA", wwdr.Issuer);
    }

    private async Task<Dictionary<string, byte[]>> UnzipAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var stream = await response.Content.ReadAsStreamAsync(Ct);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var files = new Dictionary<string, byte[]>();
        foreach (var entry in zip.Entries)
        {
            await using var content = entry.Open();
            using var memory = new MemoryStream();
            await content.CopyToAsync(memory, Ct);
            files[entry.FullName] = memory.ToArray();
        }
        return files;
    }

    private async Task<bool> IsValidCardAsync(string verificationUrl)
    {
        var token = verificationUrl.Split("/card/")[1];
        var check = await api.CreateClient().GetFromJsonAsync<VerifyMemberCard.Response>($"/api/public/card/{token}", Json.Options, Ct);
        return check!.Valid;
    }

    private static JsonNode Entry(JsonNode pass, string group, string key) =>
        pass["generic"]![group]!.AsArray().Single(f => (string?)f!["key"] == key)!;

    private static string? Field(JsonNode pass, string group, string key) => (string?)Entry(pass, group, key)["value"];

    private static string? Label(JsonNode pass, string group, string key) => (string?)Entry(pass, group, key)["label"];
}
