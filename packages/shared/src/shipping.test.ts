import { describe, expect, it } from "vitest";
import { shippingCents } from "./shipping";

const rates = [
	{ maxGrams: 500, priceCents: 700 },
	{ maxGrams: 250, priceCents: 550 },
];
const shirts = (quantity: number) => [{ weightGrams: 200, quantity }];

describe("shippingCents", () => {
	it("picks the lightest rate that fits the items and the packaging", () => {
		expect(shippingCents(rates, 50, shirts(1))).toBe(550);
		expect(shippingCents(rates, 50, shirts(2))).toBe(700);
	});

	it("has no price for a heavy order or without rates", () => {
		expect(shippingCents(rates, 50, shirts(3))).toBeNull();
		expect(shippingCents([], 50, shirts(1))).toBeNull();
	});
});
