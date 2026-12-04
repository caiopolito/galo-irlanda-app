import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { renderCss } from "./css.ts";

describe("tokens.css", () => {
	it("está em dia com src/tokens.ts (rode npm run tokens -w @galo/tokens)", () => {
		const committed = readFileSync(
			new URL("../tokens.css", import.meta.url),
			"utf8",
		);
		expect(committed).toBe(renderCss());
	});

	it("não tem azul (DESIGN.md)", () => {
		const blues = [...renderCss().matchAll(/#([0-9a-f]{6})/g)].filter(
			([, hex]) => {
				const [r, g, b] = [0, 2, 4].map((i) =>
					Number.parseInt(hex.slice(i, i + 2), 16),
				);
				return b > r + 24 && b > g + 24;
			},
		);
		expect(blues).toEqual([]);
	});
});
