using GaloIrlanda.Api.Integrations.AppleWallet;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Registra os avisos em vez de chamar o APNs. <see cref="Fail"/> simula a Apple fora do ar.</summary>
public sealed class FakeApplePushSender : IApplePushSender
{
    public List<string> Sent { get; } = [];
    public HashSet<string> Gone { get; } = [];
    public bool Fail { get; set; }

    public Task<ApplePushResult> SendAsync(string pushToken, CancellationToken ct)
    {
        if (Fail) throw new HttpRequestException("APNs fora do ar");
        Sent.Add(pushToken);
        return Task.FromResult(Gone.Contains(pushToken) ? ApplePushResult.TokenGone : ApplePushResult.Sent);
    }

    public void Reset()
    {
        Sent.Clear();
        Gone.Clear();
        Fail = false;
    }
}
