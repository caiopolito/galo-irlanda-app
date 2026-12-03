import type { Schemas } from "@galo/api-client";
import { formatMoney } from "#/lib/money";

export type PlanId = Schemas["MembershipPlan"];
export type Plan = Schemas["ListMembershipPlansItem"];

/** A tarifa marcada quando a pessoa não escolheu nenhuma. */
export const DEFAULT_PLAN: PlanId = "monthly_kit";

export const PLAN_NAMES: Record<PlanId, string> = {
	monthly: "Mensal",
	monthly_kit: "Mensal + Kit",
	yearly: "Anual",
	yearly_kit: "Anual + Kit",
};

/** As letras das plaquinhas split-flap de cada tarifa. */
export const PLAN_LETTERS: Record<PlanId, readonly string[]> = {
	monthly: ["M", "E", "N"],
	monthly_kit: ["K", "I", "T"],
	yearly: ["A", "N", "O"],
	yearly_kit: ["A", "+", "K"],
};

export const PLACEHOLDER = {
	price: "€[valor]",
	joining: "€[adesão]",
	total: "€[total]",
	kitContents: "[Itens do kit de boas-vindas]",
	kitDelivery: "[Como e quando o kit chega]",
};

export function isPlanId(value: unknown): value is PlanId {
	return typeof value === "string" && Object.hasOwn(PLAN_NAMES, value);
}

/** A escolhida, se estiver à venda; senão a padrão; senão a primeira. */
export function pickPlan(
	plans: readonly Plan[],
	wanted: PlanId | undefined,
): Plan | undefined {
	return (
		plans.find((p) => p.plan === wanted) ??
		plans.find((p) => p.plan === DEFAULT_PLAN) ??
		plans[0]
	);
}

export function money(
	cents: number | null | undefined,
	currency: string,
	placeholder = PLACEHOLDER.price,
) {
	return cents == null ? placeholder : formatMoney(cents, currency);
}

export const period = (plan: Plan) =>
	plan.interval === "year" ? "/ano" : "/mês";

/** Primeira cobrança: o período mais o kit; `null` enquanto faltar algum valor. */
export function firstCharge(plan: Plan) {
	if (plan.recurringCents == null) return null;
	if (!plan.includesKit) return plan.recurringCents;
	return plan.kitCents == null ? null : plan.recurringCents + plan.kitCents;
}

/** Quanto a anual economiza frente a 12 mensais; `null` se não der para comparar ou não houver economia. */
export function yearlySaving(plans: readonly Plan[]) {
	const monthly = plans.find((p) => p.plan === "monthly")?.recurringCents;
	const yearly = plans.find((p) => p.plan === "yearly")?.recurringCents;
	if (monthly == null || yearly == null) return null;
	const cents = monthly * 12 - yearly;
	return cents > 0
		? { cents, percent: Math.round((cents / (monthly * 12)) * 100) }
		: null;
}
