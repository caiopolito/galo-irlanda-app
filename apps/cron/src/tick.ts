export interface Env {
	API_URL: string;
	INTERNAL_SECRET: string;
}

const ATTEMPTS = 3;

/**
 * Chama o `POST /internal/cron/tick` da API. A máquina do Fly pode estar suspensa: falha de rede ou 5xx
 * ganha novas tentativas; 4xx (segredo errado) falha na hora. Lançar marca a execução como erro na Cloudflare.
 */
export async function tick(
	env: Env,
	send: typeof fetch = fetch,
	wait: (ms: number) => Promise<void> = (ms) =>
		new Promise((resolve) => setTimeout(resolve, ms)),
): Promise<void> {
	if (!env.INTERNAL_SECRET) throw new Error("Falta o segredo INTERNAL_SECRET");

	let failure = "";
	for (let attempt = 1; attempt <= ATTEMPTS; attempt++) {
		try {
			const response = await send(`${env.API_URL}/internal/cron/tick`, {
				method: "POST",
				headers: { "X-Internal-Secret": env.INTERNAL_SECRET },
				signal: AbortSignal.timeout(30_000),
			});
			if (response.ok) return;
			failure = `a API respondeu ${response.status}`;
			if (response.status < 500) break;
		} catch (error) {
			failure = error instanceof Error ? error.message : String(error);
		}
		if (attempt < ATTEMPTS) await wait(10_000);
	}
	throw new Error(`O cron falhou: ${failure}`);
}
