import { isMember } from "#/lib/roles";

/**
 * Para onde voltar depois de entrar. Só caminhos do próprio site: um endereço de fora no link
 * levaria a pessoa, já logada, para onde quem montou o link quisesse. A API confere de novo.
 */
export function safeReturnPath(value: unknown): string | undefined {
	if (typeof value !== "string" || value.length > 200) return undefined;
	if (!value.startsWith("/") || value.startsWith("//")) return undefined;
	// Barra invertida e caracteres de controle o navegador "conserta" para outro site.
	if ([...value].some((c) => c === "\\" || c.charCodeAt(0) < 32))
		return undefined;
	return value;
}

/** Vale a pena voltar para cá? Da página inicial e das telas de entrada, não. */
export function returnFrom(pathname: string, href: string) {
	return /^\/($|sign-in|sign-up)/.test(pathname)
		? undefined
		: safeReturnPath(href);
}

export function afterSignIn(
	returnTo: string | undefined,
	roles: readonly string[],
) {
	return returnTo ?? (isMember(roles) ? "/member" : "/account");
}

export function withReturn(path: string, returnTo: string | undefined) {
	return returnTo ? `${path}?returnTo=${encodeURIComponent(returnTo)}` : path;
}
