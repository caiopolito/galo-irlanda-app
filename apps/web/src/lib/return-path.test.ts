import { describe, expect, it } from "vitest";
import {
	afterSignIn,
	returnFrom,
	safeReturnPath,
	withReturn,
} from "./return-path";

describe("volta depois de entrar", () => {
	it("aceita caminhos do site", () => {
		expect(safeReturnPath("/group")).toBe("/group");
		expect(safeReturnPath("/join/details?tarifa=yearly")).toBe(
			"/join/details?tarifa=yearly",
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
		expect(returnFrom("/sign-in", "/sign-in")).toBeUndefined();
		expect(returnFrom("/sign-up", "/sign-up")).toBeUndefined();
		expect(returnFrom("/privacy", "/privacy")).toBe("/privacy");
	});

	it("leva o destino no endereço", () => {
		expect(withReturn("/sign-in", "/a?b=1")).toBe(
			"/sign-in?returnTo=%2Fa%3Fb%3D1",
		);
		expect(withReturn("/sign-in", undefined)).toBe("/sign-in");
	});

	it("sem destino, leva o sócio à área dele e os demais à conta", () => {
		expect(afterSignIn(undefined, ["member"])).toBe("/member");
		expect(afterSignIn(undefined, ["admin"])).toBe("/account");
		expect(afterSignIn("/group", ["member"])).toBe("/group");
	});
});
