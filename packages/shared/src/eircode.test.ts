import { describe, expect, it } from "vitest";
import { fullEircode } from "./eircode";

describe("fullEircode", () => {
	it("formats a whole Eircode", () => {
		expect(fullEircode("d02x285")).toBe("D02 X285");
		expect(fullEircode("D6W AB12")).toBe("D6W AB12");
	});

	it("waits while it is incomplete or not Irish", () => {
		expect(fullEircode("D02 X28")).toBeNull();
		expect(fullEircode("SW1A 1AA")).toBeNull();
	});
});
