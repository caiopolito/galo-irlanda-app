using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// O Wallet conta aqui o que deu errado com um passe: é a única pista quando a atualização falha no iPhone.
/// É anônimo (protocolo da Apple), então só vão para o log algumas linhas curtas.
/// </summary>
public static class ReceiveApplePassLog
{
    private const int MaxLines = 10, MaxLength = 300;

    public sealed record Request(IReadOnlyList<string?>? Logs);

    public static void Map(IEndpointRouteBuilder app) =>
        app.MapPost(ApplePassWebService.Prefix + "/log", Handle)
            .WithName(nameof(ReceiveApplePassLog)).ExcludeFromDescription().AllowAnonymous();

    private static Ok Handle(Request body, ILoggerFactory logs)
    {
        var log = logs.CreateLogger(nameof(ReceiveApplePassLog));
        foreach (var line in (body.Logs ?? []).OfType<string>().Take(MaxLines))
        {
            var clean = new string(line.Take(MaxLength).Select(c => char.IsControl(c) ? ' ' : c).ToArray());
            log.LogWarning("Apple Wallet: {Message}", clean);
        }
        return TypedResults.Ok();
    }
}
