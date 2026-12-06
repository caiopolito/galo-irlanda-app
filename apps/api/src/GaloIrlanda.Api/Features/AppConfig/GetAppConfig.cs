using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.AppConfig;

/// <summary>
/// O app consulta ao abrir: se a versão instalada for menor que <c>MinSupportedVersion</c>, pede para atualizar
/// (ADR 0034). Só sobe quando a API deixar de aceitar o contrato antigo (expandir → contrair, ADR 0015).
/// </summary>
public static class GetAppConfig
{
    public sealed record Response(string MinSupportedVersion);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/app-config", Handle)
            .WithName(nameof(GetAppConfig))
            .WithSummary("Versão mínima do app que a API ainda aceita");

    private static Ok<Response> Handle(IConfiguration config) =>
        TypedResults.Ok(new Response(config["App:MinSupportedVersion"] is { Length: > 0 } min ? min : "1.0.0"));
}
