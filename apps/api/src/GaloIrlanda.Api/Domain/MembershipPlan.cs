namespace GaloIrlanda.Api.Domain;

/// <summary>
/// Tarifas do "Seja sócio" (ADR 0025). É a escolha feita no checkout; depois de pago, o que fica gravado é o
/// intervalo da assinatura (<see cref="Subscription.BillingInterval"/>) e, se houver, o pedido do kit (<see cref="KitOrder"/>).
/// </summary>
public enum MembershipPlan { Monthly, MonthlyKit, Yearly, YearlyKit }

public static class MembershipPlans
{
    public static BillingInterval Interval(this MembershipPlan plan) =>
        plan is MembershipPlan.Yearly or MembershipPlan.YearlyKit ? BillingInterval.Year : BillingInterval.Month;

    public static bool IncludesKit(this MembershipPlan plan) =>
        plan is MembershipPlan.MonthlyKit or MembershipPlan.YearlyKit;
}
