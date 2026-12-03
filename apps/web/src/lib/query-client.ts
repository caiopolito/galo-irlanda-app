import { MutationCache, QueryClient } from "@tanstack/react-query";
import { errorMessage } from "./api";
import { showToast } from "./feedback/toast-store";

declare module "@tanstack/react-query" {
	interface Register {
		mutationMeta: {
			/** Aviso mostrado quando a ação dá certo. */
			success?: string | ((data: unknown, variables: unknown) => string);
			/** A própria tela mostra o erro ao lado do botão: não repetir no aviso. */
			inlineError?: boolean;
		};
	}
}

/**
 * Toda mutação dá retorno: erro vira aviso na tela (a menos de `meta.inlineError`) e
 * sucesso vira aviso quando há `meta.success`.
 */
export function createQueryClient() {
	return new QueryClient({
		defaultOptions: { queries: { staleTime: 30_000, retry: false } },
		mutationCache: new MutationCache({
			onSuccess: (data, variables, _context, mutation) => {
				const success = mutation.meta?.success;
				if (!success) return;
				showToast(
					"success",
					typeof success === "string" ? success : success(data, variables),
				);
			},
			onError: (error, _variables, _context, mutation) => {
				if (mutation.meta?.inlineError) return;
				showToast("error", errorMessage(error));
			},
		}),
	});
}
