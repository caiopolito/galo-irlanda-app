using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Quais formas de entrar, além do link por e-mail, o site deve mostrar.</summary>
public static class ListSignInProviders
{
    public sealed record Response(bool Google, bool Apple);

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/providers", Handle)
            .WithName(nameof(ListSignInProviders))
            .WithSummary("Provedores de entrada ligados");

    private static Ok<Response> Handle(SignInProviders providers) =>
        TypedResults.Ok(new Response(providers.Google, providers.Apple));
}
