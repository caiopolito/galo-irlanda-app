import { createApiClient } from "@galo/api-client";

/** Produção por padrão; para apontar a uma API local, `EXPO_PUBLIC_API_URL=http://<ip-do-pc>:5137`. */
export const API_URL =
	process.env.EXPO_PUBLIC_API_URL ?? "https://api.galoirlanda.com";

// Sem cookies: o app se identifica por token (ADR 0035), que entra com a tela de login.
export const api = createApiClient(API_URL, { withCredentials: false });
