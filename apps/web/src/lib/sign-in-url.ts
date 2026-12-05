export type SignInProvider = "google" | "apple";

/**
 * Endereço do "continuar com Google/Apple". É uma ida da própria página à API (não um `fetch`), que sai
 * para o provedor e volta com a sessão (ADR 0039).
 */
export function signInStartUrl(
	apiOrigin: string,
	provider: SignInProvider,
	locale: string,
	returnTo?: string,
) {
	const query = new URLSearchParams({ "ui-culture": locale });
	if (returnTo) query.set("returnTo", returnTo);
	return `${apiOrigin}/auth/${provider}/start?${query}`;
}
