using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace GaloIrlanda.Api.Features.Account;

/// <summary>Link de descadastro que funciona sem conta: o e-mail vai assinado (Data Protection), sem tabela.</summary>
public sealed class NewsletterLinks(IDataProtectionProvider dataProtection, IConfiguration configuration)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("GaloIrlanda.Newsletter");

    public string Token(string email) => _protector.Protect(email);

    public string UnsubscribeUrl(string email) =>
        $"{configuration["Site:PublicUrl"]}/descadastrar?token={Uri.EscapeDataString(Token(email))}";

    public string? ReadEmail(string token)
    {
        try
        {
            return _protector.Unprotect(token);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
