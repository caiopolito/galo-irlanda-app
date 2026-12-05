import { describe, expect, it } from "vitest";
import { signInStartUrl } from "./sign-in-url";

describe("signInStartUrl", () => {
	it("sends the language", () => {
		expect(signInStartUrl("https://api.teste", "google", "en")).toBe(
			"https://api.teste/auth/google/start?ui-culture=en",
		);
	});

	it("escapes where to return", () => {
		expect(
			signInStartUrl("https://api.teste", "apple", "pt-BR", "/group?a=1&b=2"),
		).toBe(
			"https://api.teste/auth/apple/start?ui-culture=pt-BR&returnTo=%2Fgroup%3Fa%3D1%26b%3D2",
		);
	});
});
