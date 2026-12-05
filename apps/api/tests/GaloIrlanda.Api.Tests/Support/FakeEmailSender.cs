using System.Text.RegularExpressions;
using GaloIrlanda.Api.Integrations.Email;

namespace GaloIrlanda.Api.Tests.Support;

public sealed partial class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    /// <summary>Simula o provedor recusando o envio (cota esgotada, fora do ar).</summary>
    public bool Fail { get; set; }

    /// <summary><c>false</c> imita o envio de desenvolvimento, que só escreve no log.</summary>
    public bool SpendsQuota { get; set; } = true;

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        if (Fail) throw new HttpRequestException("429 daily_quota_exceeded");
        Sent.Add(message);
        return Task.CompletedTask;
    }

    /// <summary>Token do último link mágico enviado para <paramref name="to"/>.</summary>
    public string LastTokenFor(string to) =>
        TokenPattern().Match(Sent.Last(m => m.To == to).Text).Groups[1].Value;

    [GeneratedRegex(@"/sign-in\?token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenPattern();
}
