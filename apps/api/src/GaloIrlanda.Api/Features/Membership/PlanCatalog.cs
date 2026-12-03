using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.Stripe;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.Membership;

/// <summary>Uma tarifa à venda: os preços do Stripe que a compõem e quanto custam.</summary>
public sealed record PlanPrice(
    MembershipPlan Plan, string RecurringPriceId, string? KitPriceId, long RecurringCents, long? KitCents);

public sealed record Catalog(string Currency, IReadOnlyList<PlanPrice> Plans)
{
    public static readonly Catalog Empty = new("EUR", []);

    public PlanPrice? Find(MembershipPlan plan) => Plans.FirstOrDefault(p => p.Plan == plan);
}

/// <summary>
/// Tarifas à venda, com os valores lidos do Stripe (a tela nunca mostra um preço diferente do cobrado) e
/// guardados em memória por alguns minutos. Preço ausente, inativo ou do tipo errado tira a tarifa da venda.
/// </summary>
public sealed class PlanCatalog(
    IStripeGateway stripe, IOptions<StripeOptions> options, TimeProvider clock, ILogger<PlanCatalog> log)
{
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private sealed record Entry(Catalog? Catalog, DateTimeOffset ExpiresAt);

    private volatile Entry? _entry;

    public void Clear() => _entry = null;

    /// <summary>
    /// Vazio quando o Stripe não está configurado; <c>null</c> quando está, mas não deu para ler a mensalidade
    /// agora. Nunca lança (a página inicial depende disto).
    /// </summary>
    public async Task<Catalog?> GetAsync(CancellationToken ct)
    {
        if (!options.Value.IsConfigured) return Catalog.Empty;
        if (_entry is { } cached && cached.ExpiresAt > clock.GetUtcNow()) return cached.Catalog;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        var (catalog, complete) = await LoadAsync(timeout.Token, ct);
        _entry = new Entry(catalog, clock.GetUtcNow() + (complete ? Fresh : RetryAfterFailure));
        return catalog;
    }

    private async Task<(Catalog? Catalog, bool Complete)> LoadAsync(CancellationToken timeout, CancellationToken ct)
    {
        var ids = options.Value.Prices;
        var complete = true;

        async Task<(string Id, StripePrice Price)?> ReadAsync(string? id, BillingInterval? interval)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            try
            {
                var price = await stripe.GetPriceAsync(id, timeout);
                var rightKind = interval is null ? !price.IsRecurring : price.Interval == interval;
                if (price is { IsActive: true, AmountCents: not null } && rightKind) return (id, price);

                // Um kit com preço recorrente seria cobrado todo mês: melhor não vender.
                log.LogError("Preço {PriceId} do Stripe está inativo, sem valor ou não é do tipo esperado ({Expected})",
                    id, interval?.ToString() ?? "cobrança única");
                return null;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                complete = false;
                log.LogError(ex, "Não foi possível ler o preço {PriceId} no Stripe", id);
                return null;
            }
        }

        if (await ReadAsync(options.Value.MonthlyPriceId, BillingInterval.Month) is not { } monthly)
            return (complete ? Catalog.Empty : null, complete);

        var yearly = await ReadAsync(ids.Yearly, BillingInterval.Year);
        var kitMonthly = await ReadAsync(ids.KitMonthly, interval: null);
        var kitYearly = await ReadAsync(ids.KitYearly, interval: null);

        var plans = new List<PlanPrice>();
        void Add(MembershipPlan plan, (string Id, StripePrice Price)? recurring, (string Id, StripePrice Price)? kit)
        {
            if (recurring is not { } r || (plan.IncludesKit() && kit is null)) return;
            plans.Add(new PlanPrice(plan, r.Id, kit?.Id, r.Price.AmountCents!.Value, kit?.Price.AmountCents));
        }

        Add(MembershipPlan.Monthly, monthly, null);
        Add(MembershipPlan.MonthlyKit, monthly, kitMonthly);
        Add(MembershipPlan.Yearly, yearly, null);
        Add(MembershipPlan.YearlyKit, yearly, kitYearly);

        return (new Catalog(monthly.Price.Currency.ToUpperInvariant(), plans), complete);
    }
}
