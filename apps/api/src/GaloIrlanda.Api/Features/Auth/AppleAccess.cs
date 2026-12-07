using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Apple;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Guarda o acesso que a Apple deu e o revoga na exclusão da conta (ADR 0041).</summary>
public sealed class AppleAccess(
    AppDbContext db, IAppleTokens apple, IDataProtectionProvider dataProtection, TimeProvider clock,
    ILogger<AppleAccess> log)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("apple-refresh-token");

    public async Task KeepAsync(Guid userId, string clientId, string refreshToken, CancellationToken ct)
    {
        var protectedToken = _protector.Protect(refreshToken);
        var token = await db.AppleTokens.FirstOrDefaultAsync(t => t.UserId == userId && t.ClientId == clientId, ct);
        if (token is null)
            db.AppleTokens.Add(token = new AppleToken { UserId = userId, ClientId = clientId, RefreshToken = protectedToken });
        else
            token.RefreshToken = protectedToken;
        token.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Revoga tudo que a pessoa deu. Não lança: a exclusão da conta não depende da Apple.</summary>
    public async Task RevokeAsync(IReadOnlyList<AppleToken> tokens, CancellationToken ct)
    {
        foreach (var token in tokens)
        {
            try
            {
                await apple.RevokeAsync(token.ClientId, _protector.Unprotect(token.RefreshToken), ct);
            }
            catch (Exception e)
            {
                log.LogError(e, "Token da Apple ilegível: acesso não revogado");
            }
        }
    }
}
