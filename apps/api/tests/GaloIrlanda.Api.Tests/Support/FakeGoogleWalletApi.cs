using System.Text.Json.Nodes;
using GaloIrlanda.Api.Integrations.GoogleWallet;

namespace GaloIrlanda.Api.Tests.Support;

/// <summary>Registra as atualizações de passe em vez de chamar o Google. <see cref="Fail"/> simula o Google fora do ar.</summary>
public sealed class FakeGoogleWalletApi : IGoogleWalletApi
{
    public List<(string ObjectId, JsonObject Pass)> Patches { get; } = [];
    public bool Fail { get; set; }

    public Task<bool> PatchGenericObjectAsync(string objectId, JsonObject genericObject, CancellationToken ct)
    {
        if (Fail) throw new HttpRequestException("Google Wallet fora do ar");
        Patches.Add((objectId, genericObject));
        return Task.FromResult(true);
    }

    public void Reset()
    {
        Patches.Clear();
        Fail = false;
    }
}
