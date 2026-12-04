import { describe, expect, it } from "vitest";
import {
	firstCharge,
	isPlanId,
	money,
	type Plan,
	pickPlan,
	yearlySaving,
} from "./plans";

const plan = (
	id: Plan["plan"],
	recurringCents: number | null,
	kitCents: number | null = null,
): Plan => ({
	plan: id,
	interval: id.startsWith("yearly") ? "year" : "month",
	includesKit: id.endsWith("_kit"),
	recurringCents,
	kitCents,
});

const PLANS = [
	plan("monthly", 500),
	plan("monthly_kit", 500, 2000),
	plan("yearly", 5400),
	plan("yearly_kit", 5400, 1600),
];

describe("tarifas", () => {
	it("soma o kit só na primeira cobrança", () => {
		expect(PLANS.map(firstCharge)).toEqual([500, 2500, 5400, 7000]);
	});

	it("não inventa total sem preço", () => {
		expect(firstCharge(plan("monthly", null))).toBeNull();
		expect(firstCharge(plan("monthly_kit", 500))).toBeNull();
		expect(money(null, "EUR")).toBe("€[valor]");
	});

	it("calcula a economia da anual frente a 12 mensais", () => {
		expect(yearlySaving(PLANS)).toEqual({ cents: 600, percent: 10 });
		expect(yearlySaving([plan("monthly", 500)])).toBeNull();
		expect(
			yearlySaving([plan("monthly", 500), plan("yearly", 6000)]),
		).toBeNull();
	});

	it("escolhe a pedida, a padrão ou a primeira à venda", () => {
		expect(pickPlan(PLANS, "yearly")?.plan).toBe("yearly");
		expect(pickPlan(PLANS, undefined)?.plan).toBe("monthly_kit");
		expect(pickPlan([plan("monthly", 500)], "yearly")?.plan).toBe("monthly");
		expect(pickPlan([], "yearly")).toBeUndefined();
	});

	it("reconhece só os códigos conhecidos", () => {
		expect(isPlanId("yearly_kit")).toBe(true);
		expect(isPlanId("toString")).toBe(false);
		expect(isPlanId(3)).toBe(false);
	});
});
