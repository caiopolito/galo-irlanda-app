import { type Env, tick } from "./tick.ts";

/** Tarefas periódicas da API pelo Cron Trigger da Cloudflare (ADR 0038). */
export default {
	async scheduled(_event: unknown, env: Env): Promise<void> {
		await tick(env);
	},
};
