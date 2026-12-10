import type { Schemas } from "@galo/api-client";
import { describe, expect, it } from "vitest";
import {
	cartLines,
	cartTotal,
	lineName,
	MAX_PER_ITEM,
	parseCart,
	withQuantity,
} from "./cart";

const variant = (id: string, priceCents: number, available = true) => ({
	id,
	label: id.toUpperCase(),
	priceCents,
	memberPriceCents: priceCents,
	available,
});

const shop: Schemas["ListShopProductsResponse"] = {
	shippingRates: [],
	packagingGrams: 50,
	products: [
		{
			id: "shirt",
			name: "Camisa",
			description: null,
			photoUrl: null,
			kind: "stock",
			memberDiscountPercent: 0,
			weightGrams: 200,
			batch: null,
			variants: [variant("p", 2500), variant("m", 2500, false)],
		},
		{
			id: "magnet",
			name: "Ímã",
			description: null,
			photoUrl: null,
			kind: "stock",
			memberDiscountPercent: 0,
			weightGrams: 20,
			batch: null,
			variants: [variant("one", 300)],
		},
	],
};

describe("withQuantity", () => {
	it("caps at the API limit and removes at zero", () => {
		expect(withQuantity({}, "a", 99)).toEqual({ a: MAX_PER_ITEM });
		expect(withQuantity({ a: 1, b: 2 }, "a", 0)).toEqual({ b: 2 });
	});
});

describe("parseCart", () => {
	it("keeps only whole quantities within the limit", () => {
		expect(parseCart('{"a":2,"b":0,"c":1.5,"d":"3","e":11}')).toEqual({ a: 2 });
	});

	it("is empty when the stored value is broken", () => {
		expect(parseCart("{oops")).toEqual({});
		expect(parseCart("null")).toEqual({});
		expect(parseCart(null)).toEqual({});
	});
});

describe("cartLines", () => {
	it("drops what is no longer for sale and totals the rest", () => {
		const lines = cartLines({ p: 2, m: 1, one: 3, gone: 1 }, shop);

		expect(lines.map(lineName)).toEqual(["Camisa (P)", "Ímã"]);
		expect(cartTotal(lines)).toBe(2 * 2500 + 3 * 300);
	});
});
