import { createApiClient } from "@galo/api-client";
import { intlLocale } from "@galo/shared";
import { readToken } from "./session";

/** Produção por padrão; para apontar a uma API local, `EXPO_PUBLIC_API_URL=http://<ip-do-pc>:5137`. */
export const API_URL =
	process.env.EXPO_PUBLIC_API_URL ?? "https://api.galoirlanda.com";

// Sem cookies: o app se identifica pelo token da sessão (ADR 0035).
export const api = createApiClient(API_URL, { withCredentials: false });

api.use({
	async onRequest({ request }) {
		// As mensagens da API saem no idioma da tela (ADR 0031).
		request.headers.set("Accept-Language", intlLocale());
		const token = await readToken();
		if (token) request.headers.set("Authorization", `Bearer ${token}`);
		return request;
	},
});
