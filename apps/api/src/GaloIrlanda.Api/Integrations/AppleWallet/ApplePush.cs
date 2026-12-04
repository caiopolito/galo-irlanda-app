using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.AppleWallet;

public enum ApplePushResult
{
    Sent,
    /// <summary>A Apple não conhece mais esse endereço: o registro pode ser apagado.</summary>
    TokenGone,
    Failed,
}

/// <summary>Aviso pelo APNs de que um passe mudou (ADR 0037). Fronteira de I/O: os testes trocam.</summary>
public interface IApplePushSender
{
    Task<ApplePushResult> SendAsync(string pushToken, CancellationToken ct);
}

/// <summary>
/// APNs em HTTP/2, autenticado com o próprio certificado do Pass Type ID. O aviso vai vazio: o iPhone é que
/// volta à API para perguntar o que mudou e baixar o passe.
/// </summary>
public sealed class ApplePushSender(
    AppleWalletSigner signer, IOptions<AppleWalletOptions> options, ILogger<ApplePushSender> log)
    : IApplePushSender, IDisposable
{
    private readonly Lock _lock = new();
    private HttpClient? _client;

    public async Task<ApplePushResult> SendAsync(string pushToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"3/device/{Uri.EscapeDataString(pushToken)}")
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("apns-topic", options.Value.PassTypeId);

        using var response = await Client().SendAsync(request, ct);
        if (response.IsSuccessStatusCode) return ApplePushResult.Sent;

        var reason = await response.Content.ReadAsStringAsync(ct);
        if (response.StatusCode == HttpStatusCode.Gone || reason.Contains("BadDeviceToken", StringComparison.Ordinal))
            return ApplePushResult.TokenGone;
        log.LogWarning("O APNs recusou o aviso do Apple Wallet: {Status} {Reason}", (int)response.StatusCode, reason);
        return ApplePushResult.Failed;
    }

    private HttpClient Client()
    {
        lock (_lock)
        {
            if (_client is not null) return _client;
            var (pass, wwdr) = signer.Certificates();
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(30),
                SslOptions = new SslClientAuthenticationOptions
                {
                    ClientCertificateContext = SslStreamCertificateContext.Create(pass, [wwdr], offline: true),
                },
            };
            return _client = new HttpClient(handler)
            {
                BaseAddress = new Uri("https://api.push.apple.com/"),
                // O aviso sai dentro de um pedido (ou do webhook do Stripe): não pode segurar quem chamou.
                Timeout = TimeSpan.FromSeconds(5),
            };
        }
    }

    public void Dispose() => _client?.Dispose();
}
