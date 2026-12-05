using FluentValidation;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Envia o link de acesso por e-mail. Responde igual para e-mail desconhecido, para não revelar quem
/// está cadastrado. Só usuários já cadastrados recebem link; quem não tem conta usa <see cref="Signup"/>.
/// </summary>
public static class RequestMagicLink
{
    public static readonly TimeSpan TokenLifetime = MagicLinks.TokenLifetime;

    /// <summary>
    /// <c>ReturnTo</c>: caminho do site para voltar depois de entrar. <c>Client</c>: <c>native</c> (o app) pede
    /// também o código de 6 dígitos no e-mail.
    /// </summary>
    public sealed record Request(string Email, string? ReturnTo = null, string? Client = null);

    public sealed record Response(string Message);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
            RuleFor(x => x.Client).Must(c => c is null or NativeSession.Client).WithMessage(_ => Texts.RequestInvalid);
        }
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/magic-link", Handle)
            .WithName(nameof(RequestMagicLink))
            .WithSummary("Envia um link de acesso por e-mail")
            .WithValidation<Request>()
            .RequireRateLimiting(AuthModule.RateLimitPolicy);

    private static async Task<Ok<Response>> Handle(Request request, AppDbContext db, MagicLinks links, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(
            u => u.Email == request.Email.Trim() && u.Status == UserStatus.Active, ct);
        if (user is not null)
            await links.SendAsync(user, request.ReturnTo, ct, withCode: request.Client == NativeSession.Client);

        return TypedResults.Ok(new Response(Texts.MagicLinkSent));
    }
}
