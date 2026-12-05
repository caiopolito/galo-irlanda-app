using System.Text;
using GaloIrlanda.Api.Common.Observability;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sentry;
using Sentry.AspNetCore;
using Sentry.Extensibility;
using Sentry.Protocol.Envelopes;

namespace GaloIrlanda.Api.Tests.Features;

/// <summary>O que sai para o Sentry: o erro, sem nada que identifique alguém (docs/monitoring.md).</summary>
public sealed class ErrorTrackingTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Logged_errors_are_sent_without_emails_or_tokens()
    {
        var token = new string('a', 60);
        var transport = new CapturingTransport();
        await using var host = WithSentry(transport);

        var log = host.Services.GetRequiredService<ILogger<ErrorTrackingTests>>();
        log.LogWarning("antes: {Email}", "rastro@exemplo.com");
        log.LogError(new InvalidOperationException("Sem conta para maria@exemplo.com"),
            "Falhou para {Email} em /card/{Token}", "joao@exemplo.com", token);
        await FlushAsync(host);

        var sent = Assert.Single(transport.Events);
        Assert.Contains("InvalidOperationException", sent);
        Assert.Contains("[removido]", sent);
        Assert.DoesNotContain("@exemplo.com", sent);
        Assert.DoesNotContain(token, sent);
    }

    [Fact]
    public async Task A_failing_request_is_sent_without_its_headers_or_address()
    {
        var transport = new CapturingTransport();
        await using var host = WithSentry(transport);
        var client = host.CreateClient();

        // Checkout sem e-mail: o webhook falha e registra o erro dentro do pedido.
        var request = StripeWebhooks.Request(new
        {
            id = "evt_sem_email",
            @object = "event",
            created = 1_793_000_000,
            type = "checkout.session.completed",
            data = new
            {
                @object = new { id = "cs_sem_email", @object = "checkout.session", mode = "subscription" },
            },
        });
        request.RequestUri = new Uri(request.RequestUri!.OriginalString + "?segredo=na-url", UriKind.Relative);
        request.Headers.Add("X-Teste", "cabecalho-secreto");
        await client.SendAsync(request, Ct);
        await FlushAsync(host);

        var sent = Assert.Single(transport.Events);
        Assert.Contains("Checkout sem e-mail", sent);
        Assert.DoesNotContain("cabecalho-secreto", sent);
        Assert.DoesNotContain("Stripe-Signature", sent);
        Assert.DoesNotContain("na-url", sent);
    }

    [Theory]
    [InlineData("conta de ana.souza+galo@exemplo.ie não existe", "conta de [removido] não existe")]
    [InlineData("evento evt_1PabcdEFGH do Stripe", "evento evt_1PabcdEFGH do Stripe")]
    public void Clean_removes_what_identifies_someone(string text, string expected) =>
        Assert.Equal(expected, ErrorTracking.Clean(text));

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithSentry(ITransport transport) =>
        api.WithWebHostBuilder(b =>
        {
            b.UseSetting("Sentry:Dsn", "https://chave@o0.ingest.de.sentry.io/1");
            b.ConfigureTestServices(s => s.Configure<SentryAspNetCoreOptions>(o => o.Transport = transport));
        });

    private async Task FlushAsync(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> host) =>
        await host.Services.GetRequiredService<IHub>().FlushAsync(TimeSpan.FromSeconds(5));

    /// <summary>Guarda o que iria para o Sentry, como texto.</summary>
    private sealed class CapturingTransport : ITransport
    {
        public List<string> Events { get; } = [];

        public async Task SendEnvelopeAsync(Envelope envelope, CancellationToken cancellationToken = default)
        {
            if (envelope.Items.All(i => i.TryGetType() != "event")) return;
            using var stream = new MemoryStream();
            await envelope.SerializeAsync(stream, null, cancellationToken);
            lock (Events) Events.Add(Encoding.UTF8.GetString(stream.ToArray()));
        }
    }
}
