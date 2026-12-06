import { describe, expect, it } from "vitest";
import { compareVersions, isBelowMinimum } from "./version";

describe("compareVersions", () => {
	it("compares numerically, not as text", () => {
		expect(compareVersions("1.10.0", "1.9.0")).toBeGreaterThan(0);
		expect(compareVersions("0.1.0", "1.0.0")).toBeLessThan(0);
	});
	it("treats missing parts as zero", () => {
		expect(compareVersions("1.2", "1.2.0")).toBe(0);
	});
});

describe("isBelowMinimum", () => {
	it("is true only for older versions", () => {
		expect(isBelowMinimum("1.0.0", "1.2.0")).toBe(true);
		expect(isBelowMinimum("1.2.0", "1.2.0")).toBe(false);
		expect(isBelowMinimum("2.0.0", "1.2.0")).toBe(false);
	});
});
