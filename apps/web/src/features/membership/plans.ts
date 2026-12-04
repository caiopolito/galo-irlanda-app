import type { Schemas } from "@galo/api-client";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";

export type PlanId = Schemas["MembershipPlan"];
export type Plan = Schemas["ListMembershipPlansItem"];

/** A tarifa marcada quando a pessoa não escolheu nenhuma. */
export const DEFAULT_PLAN: PlanId = "monthly_kit";

/** Nomes no idioma atual (calculados na leitura). */
export const PLAN_NAMES: Record<PlanId, string> = {
	get monthly() {
		return m.plan_monthly();
	},
	get monthly_kit() {
		return m.plan_monthly_kit();
	},
	get yearly() {
		return m.plan_yearly();
	},
	get yearly_kit() {
		return m.plan_yearly_kit();
	},
};

/** As letras das plaquinhas split-flap de cada tarifa. */
export const planLetters = (plan: PlanId): string[] => [
	...{
		monthly: m.letters_monthly(),
		monthly_kit: "KIT",
		yearly: m.letters_yearly(),
		yearly_kit: m.letters_yearly_kit(),
	}[plan],
];

export const PLACEHOLDER = {
	get price() {
		return m.price_placeholder();
	},
	get joining() {
		return m.joining_placeholder();
	},
	get total() {
		return m.total_placeholder();
	},
	get kitContents() {
		return m.kit_contents_placeholder();
	},
	get kitDelivery() {
		return m.kit_delivery_placeholder();
	},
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
	plan.interval === "year" ? m.per_year() : m.per_month();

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
