import { setIntlLocale } from "@galo/shared";
import { getLocale, type Locale, localizeHref } from "#/paraglide/runtime.js";

export type { Locale };
export { getLocale };

/**
 * Um caminho do site no idioma atual (ou no pedido). Para `<a>`, `history` e `location`; os `<Link>` do
 * roteador já cuidam disso. Âncoras, endereços de fora e a API ficam como estão.
 */
export function localePath(href: string, locale: Locale = getLocale()) {
	if (!href.startsWith("/") || href.startsWith("//")) return href;
	if (/^\/(api|media)(\/|$)/.test(href)) return href;
	return localizeHref(href, { locale });
}

/** Para `Intl`: inglês como se escreve na Irlanda (dia antes do mês). */
export const intlLocale = () => (getLocale() === "en" ? "en-IE" : "pt-BR");

// Datas, dinheiro e países do @galo/shared seguem o idioma do endereço.
setIntlLocale(intlLocale);

const CHOICE = "galo.locale";

export function rememberLocale(locale: Locale) {
	try {
		localStorage.setItem(CHOICE, locale);
	} catch {
		// Navegação privada: sem memória, o site continua funcionando.
	}
}

export function chosenLocale() {
	try {
		return localStorage.getItem(CHOICE);
	} catch {
		return null;
	}
}

/** Sugerir inglês (nunca redirecionar): página em português, navegador sem português, sem escolha feita. */
export function shouldSuggestEnglish(
	current: Locale,
	browserLanguages: readonly string[],
	choice: string | null,
) {
	return (
		current === "pt-BR" &&
		choice === null &&
		browserLanguages.length > 0 &&
		!browserLanguages.some((l) => l.toLowerCase().startsWith("pt"))
	);
}
