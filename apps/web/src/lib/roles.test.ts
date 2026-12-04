import { describe, expect, it } from "vitest";
import { isMember } from "./roles";

describe("isMember", () => {
	it("accepts the current and the old role name", () => {
		expect(isMember(["member"])).toBe(true);
		expect(isMember(["editor", "socio"])).toBe(true);
	});

	it("ignores other roles", () => {
		expect(isMember([])).toBe(false);
		expect(isMember(["admin", "editor"])).toBe(false);
	});
});
