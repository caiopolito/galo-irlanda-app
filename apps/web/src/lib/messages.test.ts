import { describe, expect, it } from "vitest";
import en from "../../messages/en.json";
import pt from "../../messages/pt-BR.json";

// O Paraglide deixa passar tradução faltando (cai para o português): esta é a checagem do ADR 0031.
const variables = (text: string) =>
	[...text.matchAll(/\{(\w+)\}/g)].map((m) => m[1]).sort();
const portuguese = pt as Record<string, string>;
const english = en as Record<string, string>;

describe("traduções", () => {
	it("têm as mesmas chaves nos dois idiomas", () => {
		expect(Object.keys(english).sort()).toEqual(Object.keys(portuguese).sort());
	});

	it("usam as mesmas variáveis e nenhuma está vazia", () => {
		for (const [key, text] of Object.entries(portuguese)) {
			expect(text.trim(), key).not.toBe("");
			expect(english[key]?.trim(), key).not.toBe("");
			expect(variables(english[key] ?? ""), key).toEqual(variables(text));
		}
	});
});
