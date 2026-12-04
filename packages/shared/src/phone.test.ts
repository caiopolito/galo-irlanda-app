import { describe, expect, it } from "vitest";
import {
	countryOptions,
	joinPhone,
	phoneLengthProblem,
	splitPhone,
} from "./phone";

describe("telefone", () => {
	it("separa país e número, inclusive os guardados com espaços", () => {
		expect(splitPhone("+353 85 123 4567")).toEqual({
			country: "IE",
			digits: "851234567",
		});
		expect(splitPhone("+5531999998888")).toEqual({
			country: "BR",
			digits: "31999998888",
		});
		expect(splitPhone("")).toEqual({ country: "IE", digits: "" });
		expect(splitPhone("+353 ")).toEqual({ country: "IE", digits: "" });
	});

	it("trata número sem código como irlandês e tira o zero nacional", () => {
		expect(joinPhone(splitPhone("085 123 4567"))).toBe("+353851234567");
		expect(joinPhone({ country: "IE", digits: "0851234567" })).toBe(
			"+353851234567",
		);
		expect(joinPhone({ country: "BR", digits: "" })).toBe("");
	});

	it("confere a quantidade de dígitos por país", () => {
		expect(
			phoneLengthProblem({ country: "IE", digits: "851234567" }),
		).toBeNull();
		expect(
			phoneLengthProblem({ country: "BR", digits: "31999998888" }),
		).toBeNull();
		expect(phoneLengthProblem({ country: "IE", digits: "8512" })).toBe(
			"too_short",
		);
		expect(
			phoneLengthProblem({ country: "IE", digits: "851234567890123" }),
		).toBe("too_long");
		expect(phoneLengthProblem({ country: "IE", digits: "" })).toBeNull();
	});

	it("põe Irlanda, Brasil e Reino Unido no topo, com bandeira e código", () => {
		const { pinned, others } = countryOptions();
		expect(pinned.map((o) => o.label)).toEqual(["🇮🇪 +353", "🇧🇷 +55", "🇬🇧 +44"]);
		expect(pinned.map((o) => o.name)).toEqual([
			"Irlanda",
			"Brasil",
			"Reino Unido",
		]);
		expect(others.some((o) => o.country === "IE")).toBe(false);
	});
});
