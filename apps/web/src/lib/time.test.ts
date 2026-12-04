import { afterEach, describe, expect, it } from "vitest";
import { getLocale, overwriteGetLocale } from "#/paraglide/runtime.js";
import { formatMoney } from "./money";
import { formatDualTime } from "./time";

// As regras de fuso são testadas em @galo/shared; aqui, que o site passa o idioma da tela (ADR 0031).
describe("idioma das datas e do dinheiro", () => {
	const original = getLocale;
	afterEach(() => overwriteGetLocale(original));

	it("segue o português por padrão", () => {
		expect(formatDualTime(new Date("2026-11-07T00:30:00Z"))).toBe(
			"00:30 Dublin · sex 21:30 BH",
		);
	});

	it("muda para o inglês da Irlanda nas páginas em /en", () => {
		overwriteGetLocale(() => "en");
		expect(formatDualTime(new Date("2026-11-07T00:30:00Z"))).toBe(
			"00:30 Dublin · Fri 21:30 BH",
		);
		expect(formatMoney(1550)).toBe("€15.50");
	});
});
