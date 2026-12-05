import { createApiClient } from "@galo/api-client";
import { intlLocale } from "@galo/shared";
import { API_URL } from "./config";
import { readToken } from "./session";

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
