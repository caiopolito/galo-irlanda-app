import { describe, expect, it } from "vitest";
import { modernHref } from "./legacy-routes";

describe("endereços antigos", () => {
	it.each([
		["/entrar?token=abc", "/sign-in?token=abc"],
		[
			"/criar-conta/confirmar?token=a&voltar=%2Fgrupo",
			"/sign-up/confirm?token=a&returnTo=%2Fgroup",
		],
		["/carteirinha/CfDJ8-abc_123", "/card/CfDJ8-abc_123"],
		["/seja-socio?ref=ABCD2345", "/join?ref=ABCD2345"],
		[
			"/seja-socio/dados?tarifa=yearly&cancelado=1",
			"/join/details?plan=yearly&canceled=1",
		],
		["/descadastrar?token=x%2By", "/unsubscribe?token=x%2By"],
		["/socio#pagamentos", "/member#billing"],
		["/socio/perfil", "/account"],
		["/conta/", "/account"],
		["/admin/eventos/123", "/admin/events/123"],
		["/admin/noticias/novo", "/admin/posts/new"],
		["/#partidas", "/#matches"],
		["/member#jogos", "/member#matches"],
		["/sign-in?returnTo=%2Fsocio", null],
	])("%s vira %s", (old, expected) => {
		expect(modernHref(old)).toBe(expected);
	});

	it.each([
		"/",
		"/#photos",
		"/member#benefits",
		"/join?ref=ABCD2345",
		"/account",
		"/qualquer-coisa",
		"/socios",
	])("não mexe em %s", (href) => {
		expect(modernHref(href)).toBeNull();
	});

	it("nunca leva para outro site", () => {
		// O host de "//…" é descartado: sobra um caminho nosso.
		expect(modernHref("//mal.example?voltar=/x")).toBe("/?returnTo=%2Fx");
		expect(
			modernHref("https://galoirlanda.com//mal.example?tarifa=1"),
		).toBeNull();
	});
});
