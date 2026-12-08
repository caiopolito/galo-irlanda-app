using GaloIrlanda.Api.Integrations.AwsLocation;

namespace GaloIrlanda.Api.Tests.Support;

public sealed class FakeAddressLookup : IAddressLookup
{
    public List<string> Asked { get; } = [];
    public FoundAddress? Result { get; set; }

    public void Reset()
    {
        Asked.Clear();
        Result = null;
    }

    public Task<FoundAddress?> FindAsync(string eircode, CancellationToken ct)
    {
        Asked.Add(eircode);
        return Task.FromResult(Result);
    }
}
