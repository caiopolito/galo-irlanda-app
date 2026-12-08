/**
 * O frete de um pedido pelas faixas de peso da loja: a mais leve que comporta os itens e a embalagem.
 * `null` sem faixas ou pesado demais para o correio. É só a prévia: quem cobra é a API.
 */
export function shippingCents(
	rates: readonly { maxGrams: number; priceCents: number }[],
	packagingGrams: number,
	lines: readonly { weightGrams: number; quantity: number }[],
): number | null {
	const grams = lines.reduce(
		(sum, l) => sum + l.weightGrams * l.quantity,
		packagingGrams,
	);
	const fitting = rates
		.filter((r) => r.maxGrams >= grams)
		.sort((a, b) => a.maxGrams - b.maxGrams);
	return fitting[0]?.priceCents ?? null;
}
