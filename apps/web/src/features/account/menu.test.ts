import { describe, expect, it } from "vitest";
import { accountLinks, initial } from "./menu";

const labels = (roles: string[]) => accountLinks(roles).map((l) => l.label);

describe("menu da conta", () => {
	it("leva o sócio à área dele e ao perfil", () => {
		expect(labels(["socio"])).toEqual(["Área do sócio", "Meu perfil"]);
	});

	it("convida quem não é sócio", () => {
		expect(labels([])).toEqual(["Meu perfil", "Seja sócio"]);
	});

	it("mostra o painel só para a equipe", () => {
		expect(labels(["admin"])).toEqual([
			"Meu perfil",
			"Seja sócio",
			"Painel admin",
		]);
		expect(labels(["editor", "socio"])).toContain("Painel admin");
		expect(labels(["socio"])).not.toContain("Painel admin");
	});

	it("tira a inicial do nome", () => {
		expect(initial("  maria ")).toBe("M");
		expect(initial("")).toBe("?");
	});
});
