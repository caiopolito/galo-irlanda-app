import { describe, expect, it } from "vitest";
import { phoneProblem } from "./phone";

// As regras de país e dígitos são testadas em @galo/shared; aqui, só o texto.
describe("telefone", () => {
	it("explica a quantidade de dígitos errada", () => {
		expect(phoneProblem({ country: "IE", digits: "851234567" })).toBeNull();
		expect(phoneProblem({ country: "IE", digits: "8512" })).toMatch(/Faltam/);
		expect(phoneProblem({ country: "IE", digits: "851234567890123" })).toMatch(
			/demais/,
		);
		expect(phoneProblem({ country: "IE", digits: "" })).toBeNull();
	});
});
