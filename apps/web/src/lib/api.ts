import { createApiClient } from "@galo/api-client";
import { ApiError, setApiErrorTexts } from "@galo/shared";
import { getLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";

const isServer = typeof window === "undefined";

/**
 * Endereço da API. Produção: `VITE_API_URL`. Desenvolvimento: no navegador, "/api" passa pelo proxy
 * do Vite; no servidor (renderização da landing), a API é chamada direto.
 */
export const apiBaseUrl =
	import.meta.env.VITE_API_URL ?? (isServer ? "http://localhost:5137" : "");

export const api = createApiClient(apiBaseUrl, { withCredentials: !isServer });

// A API responde no idioma da tela, não no do navegador (ADR 0031).
api.use({
	onRequest({ request }) {
		request.headers.set("Accept-Language", getLocale());
		return request;
	},
});

// Erros e respostas da API moram em @galo/shared (ADR 0034); aqui, os textos no idioma da tela.
setApiErrorTexts({
	conflict: m.error_conflict,
	forbidden: m.error_forbidden,
	fields: m.error_fields,
	generic: m.error_generic,
	network: m.error_network,
});

export {
	ApiError,
	errorMessage,
	type Problem,
	photoUrl,
	unwrap,
} from "@galo/shared";

/** Upload de arquivo (multipart), fora do client tipado. */
export async function uploadPhoto(file: File) {
	const body = new FormData();
	body.append("file", file);
	const response = await fetch(
		`${import.meta.env.VITE_API_URL ?? ""}/api/admin/photos`,
		{
			method: "POST",
			body,
			credentials: "include",
			headers: { "X-Galo-Csrf": "1", "Accept-Language": getLocale() },
		},
	);
	if (!response.ok)
		throw new ApiError(
			response.status,
			await response.json().catch(() => ({})),
		);
	return (await response.json()) as {
		id: string;
		baseUrl: string;
		width: number;
		height: number;
		version: number;
	};
}
