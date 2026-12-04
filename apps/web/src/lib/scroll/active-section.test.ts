import { describe, expect, it } from "vitest";
import { activeSection, type SectionPosition } from "./active-section";

const section = (id: string, top: number, height = 200): SectionPosition => ({
	id,
	top,
	height,
	offset: 96,
});

// Como no painel: pagamentos e votação lado a lado, benefícios logo abaixo.
const PAGE = [
	section("jogos", 630, 170),
	section("pagamentos", 820, 220),
	section("votacao", 820, 220),
	section("beneficios", 1070, 150),
];

/** Rola a página inteira e devolve a ordem em que as seções foram marcadas. */
function scrollThrough(maxScroll: number, viewportHeight: number) {
	const seen: (string | null)[] = [];
	for (let scrollY = 0; scrollY <= maxScroll; scrollY += 5) {
		const id = activeSection(PAGE, { scrollY, maxScroll, viewportHeight });
		if (seen.at(-1) !== id) seen.push(id);
	}
	return seen;
}

const ALL = [null, "jogos", "pagamentos", "votacao", "beneficios"];

describe("seção ativa conforme a rolagem", () => {
	it.each([
		["janela baixa", 1100, 640],
		["janela comum", 800, 900],
		["janela alta, pouca rolagem", 300, 1400],
	])("marca todas as seções, em ordem (%s)", (_, maxScroll, height) => {
		expect(scrollThrough(maxScroll, height)).toEqual(ALL);
	});

	it("volta para o topo mesmo com uma seção clicada antes", () => {
		const state = { scrollY: 0, maxScroll: 800, viewportHeight: 900 };
		expect(activeSection(PAGE, state, "votacao")).toBeNull();
	});

	it("mantém a clicada enquanto a janela está onde o clique deixou", () => {
		const state = { scrollY: 724, maxScroll: 1100, viewportHeight: 640 };
		expect(activeSection(PAGE, state, "pagamentos")).toBe("pagamentos");
		expect(activeSection(PAGE, state, "votacao")).toBe("votacao");
	});

	it("respeita a clicada que não consegue subir até o topo", () => {
		const state = { scrollY: 300, maxScroll: 300, viewportHeight: 1400 };
		expect(activeSection(PAGE, state, "jogos")).toBe("jogos");
		expect(activeSection(PAGE, state)).toBe("beneficios");
	});

	it("sem rolagem na página, marca só a clicada", () => {
		const state = { scrollY: 0, maxScroll: 0, viewportHeight: 2000 };
		expect(activeSection(PAGE, state)).toBeNull();
		expect(activeSection(PAGE, state, "beneficios")).toBe("beneficios");
	});
});
