using System.Globalization;
using Microsoft.AspNetCore.DataProtection;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Link de uso curto para o app abrir o passe no Safari (que mostra o diálogo "Adicionar"): o app tem a sessão
/// por token, o Safari não, então o endereço leva um token assinado com o dono do passe e a validade.
/// </summary>
public sealed class AppleWalletLinks(IDataProtectionProvider dataProtection, TimeProvider clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("GaloIrlanda.AppleWalletLink");

    public string Create(Guid userId) =>
        _protector.Protect($"{userId:N}:{(clock.GetUtcNow() + Lifetime).ToUnixTimeSeconds()}");

    /// <summary>O dono do passe, ou <c>null</c> se o token for inválido ou já tiver vencido.</summary>
    public Guid? Read(string token)
    {
        try
        {
            var parts = _protector.Unprotect(token).Split(':');
            return parts.Length == 2
                && long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)
                && clock.GetUtcNow().ToUnixTimeSeconds() <= expires
                && Guid.TryParseExact(parts[0], "N", out var userId)
                    ? userId
                    : null;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }
}
