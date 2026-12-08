using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Validation;
using GaloIrlanda.Api.Integrations.AwsLocation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Preenche o endereço de entrega a partir do Eircode. É POST para o Eircode (que aponta uma casa) não ficar
/// no endereço das requisições. Não achar, não ter chave ou passar do teto dá no mesmo: a pessoa digita.
/// </summary>
public static class FindAddress
{
    public sealed record Request(string Eircode);

    public sealed record Response(string? Line1, string? Line2, string? Town, string? County);

    public sealed class Validator : AbstractValidator<Request>
    {
        public Validator() =>
            RuleFor(x => x.Eircode).NotEmpty().Must(Eircodes.IsValid).WithMessage(_ => Texts.EircodeInvalid);
    }

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/address", Handle)
            .WithName(nameof(FindAddress))
            .WithSummary("Endereço a partir do Eircode")
            .WithValidation<Request>();

    private static async Task<Results<Ok<Response>, NotFound, ValidationProblem>> Handle(
        Request request, CurrentUser currentUser, AddressLookupAllowance allowance, IAddressLookup lookup,
        CancellationToken ct)
    {
        if (!allowance.TryTake(currentUser.Id!.Value)) return TypedResults.NotFound();
        return await lookup.FindAsync(Eircodes.Normalize(request.Eircode), ct) is { } found
            ? TypedResults.Ok(new Response(found.Line1, found.Line2, found.Town, found.County))
            : TypedResults.NotFound();
    }
}
