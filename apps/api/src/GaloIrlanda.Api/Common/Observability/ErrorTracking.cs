using System.Text.RegularExpressions;
using Sentry;
using Sentry.AspNetCore;
using Sentry.Extensibility;

namespace GaloIrlanda.Api.Common.Observability;

/// <summary>
/// Erros da API no Sentry (ADR 0007): exceções não tratadas e tudo que é registrado com <c>LogError</c>.
/// Sem <c>Sentry:Dsn</c> fica desligado. Nada que identifique alguém sai daqui: sem pessoa, sem endereço,
/// cabeçalhos ou corpo do pedido, sem o rastro de logs, e e-mails e tokens apagados das mensagens
/// (docs/monitoring.md).
/// </summary>
public static partial class ErrorTracking
{
    private const string Removed = "[removido]";

    public static WebApplicationBuilder AddErrorTracking(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration["Sentry:Dsn"])) return builder;
        builder.WebHost.UseSentry((SentryAspNetCoreOptions options) => Configure(options));
        return builder;
    }

    private static void Configure(SentryAspNetCoreOptions options)
    {
        options.SendDefaultPii = false;
        options.MaxRequestBodySize = RequestSize.None;
        // Breadcrumbs são os logs anteriores: em desenvolvimento, até o e-mail com o link de acesso.
        options.MaxBreadcrumbs = 0;
        options.AutoSessionTracking = false;
        options.SetBeforeSend(Scrub);
    }

    private static SentryEvent Scrub(SentryEvent e)
    {
        // Do pedido fica só o método. O endereço pode levar o token da carteirinha ou de descadastro, e os
        // cabeçalhos, segredos (assinatura do Stripe, X-Internal-Secret). A rota vai no nome da transação.
        e.Request = new SentryRequest { Method = e.Request.Method };
        e.User = new SentryUser();
        e.ServerName = null;
        e.UnsetTag("RequestPath");

        if (e.TransactionName is { } transaction) e.TransactionName = Clean(transaction);
        if (e.Message is { } message)
            e.Message = new SentryMessage { Message = Clean(message.Formatted ?? message.Message) };
        foreach (var exception in e.SentryExceptions ?? [])
            exception.Value = Clean(exception.Value);
        foreach (var (key, value) in e.Tags.ToList())
            e.SetTag(key, Clean(value) ?? "");
        foreach (var (key, value) in e.Extra.ToList())
            if (value is string text) e.SetExtra(key, Clean(text));
        return e;
    }

    /// <summary>Apaga e-mails e os tokens que andam em endereços.</summary>
    public static string? Clean(string? text) =>
        text is null ? null : Token().Replace(Email().Replace(text, Removed), Removed);

    [GeneratedRegex(@"[A-Za-z0-9._%+'-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex Email();

    /// <summary>Sequências longas sem espaço: tokens assinados (Data Protection), de login e de aviso.</summary>
    [GeneratedRegex(@"(?<![A-Za-z0-9_-])[A-Za-z0-9_-]{40,}(?![A-Za-z0-9_-])")]
    private static partial Regex Token();
}
