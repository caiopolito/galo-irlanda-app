import { describe, expect, it } from "vitest";
import { toCents, toEuros } from "./euros";

describe("toCents", () => {
	it("accepts comma or dot", () => {
		expect(toCents("12,50")).toBe(1250);
		expect(toCents(" 12.5 ")).toBe(1250);
		expect(toCents("3")).toBe(300);
		expect(toCents("0,05")).toBe(5);
	});

	it("rejects what is not an amount", () => {
		for (const value of ["", "abc", "-1", "1,234", "1.000,00"])
			expect(toCents(value)).toBeNull();
	});

	it("round-trips", () => {
		expect(toCents(toEuros(1999))).toBe(1999);
	});
});
