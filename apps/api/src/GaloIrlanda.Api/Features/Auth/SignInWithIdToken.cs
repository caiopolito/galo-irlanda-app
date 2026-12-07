using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Integrations.Apple;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// O app entra com Google ou Apple (ADR 0040): manda o <c>id_token</c> obtido no aparelho e recebe o token da
/// sessão. Qual conta entra, ou nasce, é decidido pelas regras do site (<see cref="ExternalSignIn"/>).
/// </summary>
public static class SignInWithIdToken
{
    /// <param name="Nonce">O valor aleatório cujo SHA-256 foi mandado ao provedor.</param>
    /// <param name="FullName">A Apple entrega o nome ao app só na primeira vez, fora do token.</param>
    /// <param name="AuthorizationCode">Só da Apple: serve para revogar o acesso na exclusão (ADR 0041).</param>
    public sealed record Request(string IdToken, string Nonce, string? FullName, string? AuthorizationCode = null);

    public sealed record Response(
        string SessionToken, Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles, bool Created);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8000);
            RuleFor(x => x.Nonce).NotEmpty().MinimumLength(16).MaximumLength(200);
            RuleFor(x => x.FullName).MaximumLength(120);
            RuleFor(x => x.AuthorizationCode).MaximumLength(2000);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/native/{provider}", Handle)
            .WithName(nameof(SignInWithIdToken))
            .WithSummary("O app entra com o id_token do Google ou da Apple")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Results<Ok<Response>, ValidationProblem, NotFound>> Handle(
        string provider, Request request, NativeIdTokens tokens, ExternalSignIn signIn, SessionTicketStore sessions,
        IAppleTokens appleTokens, AppleAccess appleAccess, HttpContext http, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(tokens.Audience(provider))) return TypedResults.NotFound();
        if (await tokens.ValidateAsync(provider, request.IdToken, request.Nonce) is not { } token)
            return Invalid(Texts.ExternalSignInFailed);

        var identity = ExternalIdentity.From(
            provider, token.Subject,
            claim => token.TryGetPayloadValue<object>(claim, out var value) ? value.ToString() : null,
            provider == ExternalProviders.Apple ? request.FullName : null);
        var result = await signIn.RunAsync(identity, Languages.Current, ct);
        if (result.User is not { } user)
        {
            return Invalid(result.Error switch
            {
                ExternalSignInError.Link => Texts.ExternalSignInLink,
                ExternalSignInError.Email => Texts.ExternalSignInEmail,
                _ => Texts.ExternalSignInAccount,
            });
        }

        if (provider == ExternalProviders.Apple && !string.IsNullOrEmpty(request.AuthorizationCode))
        {
            var clientId = tokens.Audience(provider)!;
            var grant = await appleTokens.RedeemAsync(clientId, request.AuthorizationCode, ct);
            if (grant?.Subject == token.Subject)
                await appleAccess.KeepAsync(user.Id, clientId, grant.RefreshToken, ct);
        }

        var session = await NativeSession.StartAsync(sessions, http, user, ct);
        return TypedResults.Ok(new Response(
            session, user.Id, user.Email, user.DisplayName, user.Roles.Select(r => r.Role).ToList(), result.Created));
    }

    private static ValidationProblem Invalid(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["idToken"] = [message] });
}
