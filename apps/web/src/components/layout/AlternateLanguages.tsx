import { useLocation } from "@tanstack/react-router";
import { localePath } from "#/lib/locale";
import { locales } from "#/paraglide/runtime.js";

const SITE = "https://galoirlanda.com";

/** Diz aos buscadores onde está esta página em cada idioma. */
export function AlternateLanguages() {
	const pathname = useLocation({ select: (location) => location.pathname });
	return locales.map((locale) => (
		<link
			key={locale}
			rel="alternate"
			hrefLang={locale}
			href={`${SITE}${localePath(pathname, locale)}`}
		/>
	));
}
