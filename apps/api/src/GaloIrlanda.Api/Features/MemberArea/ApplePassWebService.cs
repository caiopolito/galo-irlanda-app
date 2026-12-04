namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Web service do PassKit (protocolo da Apple): é o Wallet do iPhone que chama. Fica fora de <c>/api</c>, porque
/// ele não manda o header anti-CSRF; a autenticidade vem do <c>authenticationToken</c> que vai dentro do passe.
/// </summary>
public static class ApplePassWebService
{
    /// <summary>O <c>webServiceURL</c> do passe aponta para <c>/apple-wallet</c>; o <c>v1</c> o Wallet acrescenta.</summary>
    public const string Prefix = "/apple-wallet/v1";

    public const string Scheme = "ApplePass ";

    /// <summary>O sócio dono do passe, se o pedido trouxe o token daquele passe.</summary>
    public static Guid? Authorize(HttpRequest request, AppleWalletPass pass, string passTypeId, string serialNumber)
    {
        var header = request.Headers.Authorization.ToString();
        if (passTypeId != pass.PassTypeId || !header.StartsWith(Scheme, StringComparison.Ordinal)) return null;
        if (!Guid.TryParseExact(serialNumber, "N", out var userId)) return null;
        return pass.IsValidToken(header[Scheme.Length..], userId) ? userId : null;
    }
}
