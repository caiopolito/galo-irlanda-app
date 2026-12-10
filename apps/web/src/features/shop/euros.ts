/** "12,50" ou "12.5" vira 1250 centavos; `null` se não for um valor em euros. */
export function toCents(value: string) {
	const match = /^(\d{1,6})(?:[.,](\d{1,2}))?$/.exec(value.trim());
	if (!match) return null;
	return Number(match[1]) * 100 + Number((match[2] ?? "").padEnd(2, "0"));
}

/** O contrário, para preencher o campo: 1250 vira "12.50". */
export const toEuros = (cents: number) => (cents / 100).toFixed(2);
