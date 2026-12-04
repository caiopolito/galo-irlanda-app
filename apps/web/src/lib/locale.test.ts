import { describe, expect, it } from "vitest";
import { localePath, shouldSuggestEnglish } from "./locale";

describe("idioma no endereço", () => {
	it("põe /en nos caminhos do site, preservando consulta e âncora", () => {
		expect(localePath("/join?ref=A#x", "en")).toBe("/en/join?ref=A#x");
		expect(localePath("/#matches", "en")).toBe("/en#matches");
		expect(localePath("/", "en")).toBe("/en");
	});

	it("tira o /en ao voltar para o português, sem duplicar", () => {
		expect(localePath("/en/join", "pt-BR")).toBe("/join");
		expect(localePath("/en/join", "en")).toBe("/en/join");
	});

	it.each([
		"#contact",
		"https://chat.whatsapp.com/x",
		"//outro.site",
		"mailto:a@b.c",
		"/api/public/events.ics?slug=x",
		"/media/foto.webp",
	])("não mexe em %s", (href) => {
		expect(localePath(href, "en")).toBe(href);
	});
});

describe("sugestão de inglês", () => {
	it("só aparece para quem não lê português e ainda não escolheu", () => {
		expect(shouldSuggestEnglish("pt-BR", ["en-IE", "en"], null)).toBe(true);
		expect(shouldSuggestEnglish("pt-BR", ["en-IE", "pt-BR"], null)).toBe(false);
		expect(shouldSuggestEnglish("pt-BR", ["en"], "pt-BR")).toBe(false);
		expect(shouldSuggestEnglish("en", ["en"], null)).toBe(false);
		expect(shouldSuggestEnglish("pt-BR", [], null)).toBe(false);
	});
});
