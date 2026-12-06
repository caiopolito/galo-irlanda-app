/** Compara versões "1.2.3": negativo se `a` é mais antiga que `b`, 0 se iguais, positivo se mais nova. Parte ausente vale 0. */
export function compareVersions(a: string, b: string): number {
	const parse = (v: string) =>
		v.split(".").map((p) => Number.parseInt(p, 10) || 0);
	const [pa, pb] = [parse(a), parse(b)];
	for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
		const diff = (pa[i] ?? 0) - (pb[i] ?? 0);
		if (diff !== 0) return diff;
	}
	return 0;
}

/** O app é mais antigo do que a versão mínima que a API aceita (`GET /api/public/app-config`). */
export function isBelowMinimum(current: string, minimum: string): boolean {
	return compareVersions(current, minimum) < 0;
}
