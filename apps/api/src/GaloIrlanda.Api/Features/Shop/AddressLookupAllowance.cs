namespace GaloIrlanda.Api.Features.Shop;

/// <summary>
/// Cada busca de endereço custa dinheiro, e o alerta de orçamento da AWS só avisa: o teto fica aqui. Por dia,
/// 10 por pessoa e 200 no total. Em memória: reiniciar a API zera, o que basta para segurar abuso.
/// </summary>
public sealed class AddressLookupAllowance(TimeProvider clock)
{
    public const int PerUser = 10;
    public const int Total = 200;

    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, int> _used = [];
    private DateOnly _day;
    private int _total;

    public bool TryTake(Guid userId)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        lock (_gate)
        {
            if (today != _day)
            {
                _day = today;
                _total = 0;
                _used.Clear();
            }
            var used = _used.GetValueOrDefault(userId);
            if (used >= PerUser || _total >= Total) return false;
            _used[userId] = used + 1;
            _total++;
            return true;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _used.Clear();
            _total = 0;
        }
    }
}
