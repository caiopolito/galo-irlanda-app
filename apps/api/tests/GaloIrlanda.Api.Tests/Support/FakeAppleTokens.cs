using GaloIrlanda.Api.Integrations.Apple;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Registra as revogações. O código "codigo:{sub}" vira um token daquela pessoa; outro é recusado.</summary>
public sealed class FakeAppleTokens : IAppleTokens
{
    public List<(string ClientId, string RefreshToken)> Revoked { get; } = [];

    public Task<AppleGrant?> RedeemAsync(string clientId, string authorizationCode, CancellationToken ct) =>
        Task.FromResult(authorizationCode.Split(':') is ["codigo", var subject]
            ? new AppleGrant($"refresh-{subject}", subject)
            : null);

    public Task RevokeAsync(string clientId, string refreshToken, CancellationToken ct)
    {
        Revoked.Add((clientId, refreshToken));
        return Task.CompletedTask;
    }

    public void Reset() => Revoked.Clear();
}
