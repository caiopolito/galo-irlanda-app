import { describe, expect, it } from "vitest";
import {
	afterSignIn,
	returnFrom,
	safeReturnPath,
	withReturn,
} from "./return-path";

describe("volta depois de entrar", () => {
	it("aceita caminhos do site", () => {
		expect(safeReturnPath("/grupo")).toBe("/grupo");
		expect(safeReturnPath("/seja-socio/dados?tarifa=yearly")).toBe(
			"/seja-socio/dados?tarifa=yearly",
		);
	});

	it.each([
		"https://mal.example",
		"//mal.example",
		"/\\mal.example",
		"/\tmal",
		"javascript:alert(1)",
		"",
		42,
	])("recusa %j", (value) => {
		expect(safeReturnPath(value)).toBeUndefined();
	});

	it("não volta para a página inicial nem para as telas de entrada", () => {
		expect(returnFrom("/", "/#fotos")).toBeUndefined();
		expect(returnFrom("/entrar", "/entrar")).toBeUndefined();
		expect(returnFrom("/criar-conta", "/criar-conta")).toBeUndefined();
		expect(returnFrom("/privacidade", "/privacidade")).toBe("/privacidade");
	});

	it("leva o destino no endereço", () => {
		expect(withReturn("/entrar", "/a?b=1")).toBe("/entrar?voltar=%2Fa%3Fb%3D1");
		expect(withReturn("/entrar", undefined)).toBe("/entrar");
	});

	it("sem destino, leva o sócio à área dele e os demais à conta", () => {
		expect(afterSignIn(undefined, ["socio"])).toBe("/socio");
		expect(afterSignIn(undefined, ["admin"])).toBe("/conta");
		expect(afterSignIn("/grupo", ["socio"])).toBe("/grupo");
	});
});
