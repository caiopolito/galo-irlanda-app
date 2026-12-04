export interface SectionPosition {
	id: string;
	/** Posições na página (não na janela). */
	top: number;
	height: number;
	/** Onde a seção para quando se clica nela (`scroll-margin-top`). */
	offset: number;
}

export interface ScrollState {
	scrollY: number;
	maxScroll: number;
	viewportHeight: number;
}

/** Seções lado a lado começam praticamente na mesma altura. */
const SAME_ROW = 8;
/** A seção assume quando chega ao quarto de cima da janela. */
const READING_LINE = 0.25;
/** Menor trecho de rolagem que cada seção ganha, quando a página é curta demais para todas. */
const MIN_STRETCH = 120;

/**
 * A rolagem em que cada seção passa a ser a atual, em ordem crescente. Toda seção ganha um trecho:
 * as que estão lado a lado dividem o da linha, e as do fim da página, que nunca chegariam à linha de
 * leitura, são espremidas no que sobra de rolagem.
 */
function startPoints(
	sections: readonly SectionPosition[],
	{ maxScroll, viewportHeight }: ScrollState,
) {
	const rows: SectionPosition[][] = [];
	for (const section of sections) {
		const row = rows.at(-1);
		if (row && Math.abs(section.top - row[0].top) < SAME_ROW) row.push(section);
		else rows.push([section]);
	}
	const start = (s: SectionPosition) =>
		s.top - s.offset - viewportHeight * READING_LINE;

	const points = rows.flatMap((row, index) => {
		const from = start(row[0]);
		const next = rows[index + 1];
		const to = next
			? start(next[0])
			: from + Math.max(...row.map((s) => s.height));
		return row.map((_, i) => from + ((to - from) * i) / row.length);
	});

	const stretch = Math.min(MIN_STRETCH, maxScroll / (points.length + 1));
	let limit = maxScroll - stretch / 2;
	for (let i = points.length - 1; i >= 0; i--) {
		points[i] = Math.min(points[i], limit);
		limit = points[i] - stretch;
	}
	return points;
}

/**
 * A seção que a pessoa está vendo, ou `null` no topo da página. `preferred` é a última clicada: vale
 * enquanto a janela está onde o clique a deixou. `sections` vem na ordem em que aparecem na página.
 */
export function activeSection(
	sections: readonly SectionPosition[],
	state: ScrollState,
	preferred?: string,
): string | null {
	const { scrollY, maxScroll } = state;

	const clicked = sections.find((s) => s.id === preferred);
	if (clicked) {
		const landing = Math.max(
			0,
			Math.min(clicked.top - clicked.offset, maxScroll),
		);
		if (Math.abs(scrollY - landing) < SAME_ROW) return clicked.id;
	}
	if (scrollY < SAME_ROW) return null;

	const points = startPoints(sections, state);
	// Os pontos crescem: quantos já ficaram para trás diz qual é o atual.
	const passed = points.filter((point) => scrollY >= point).length;
	return passed === 0 ? null : sections[passed - 1].id;
}
