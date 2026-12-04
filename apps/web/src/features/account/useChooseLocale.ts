import { useQueryClient } from "@tanstack/react-query";
import type { MouseEvent } from "react";
import { meQueryKey } from "#/features/admin/hooks/useMe";
import { api, unwrap } from "#/lib/api";
import { type Locale, rememberLocale } from "#/lib/locale";

/** Quanto a troca de página espera a API guardar a escolha. */
const SAVE_LIMIT = 2000;

function save(locale: Locale) {
	const saved = unwrap(
		api.PUT("/api/account/locale", { body: { locale } }),
		// Sem aviso: a página troca de idioma de qualquer jeito.
	).catch(() => {});
	const limit = new Promise((resolve) => setTimeout(resolve, SAVE_LIMIT));
	return Promise.race([saved, limit]);
}

/**
 * Clique num link de idioma: o navegador lembra a escolha e, para quem tem conta, ela é guardada antes
 * de a página recarregar, para valer nos e-mails e na carteirinha (ADR 0031).
 */
export function useChooseLocale() {
	const queryClient = useQueryClient();

	return (event: MouseEvent<HTMLAnchorElement>, locale: Locale) => {
		rememberLocale(locale);
		if (!queryClient.getQueryData(meQueryKey)) return;
		// Abrir em outra aba continua sendo do navegador.
		if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
			void save(locale);
			return;
		}
		event.preventDefault();
		const { href } = event.currentTarget;
		void save(locale).then(() => window.location.assign(href));
	};
}
