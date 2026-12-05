using GaloIrlanda.Api.Common.Localization;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>"Continuar com Google/Apple": o navegador vem aqui e sai para o provedor.</summary>
public static class StartExternalSignIn
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/auth/{provider}/start", Handle)
            .WithName(nameof(StartExternalSignIn))
            .ExcludeFromDescription()
            .AllowAnonymous()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static Results<ChallengeHttpResult, NotFound> Handle(string provider, string? returnTo, SignInProviders providers) =>
        providers.Has(provider)
            ? TypedResults.Challenge(ExternalProviders.Properties(returnTo, Languages.Current), [provider])
            : TypedResults.NotFound();
}
