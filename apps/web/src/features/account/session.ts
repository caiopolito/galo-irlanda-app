import type { QueryClient } from "@tanstack/react-query";
import { meQueryKey } from "#/features/admin/hooks/useMe";

/**
 * Depois de sair (ou excluir a conta): marca "sem sessão" e joga fora o resto. Sem `clear()`, que solta
 * quem está olhando a sessão e deixa o cabeçalho "logado". Saia da tela privada antes de chamar.
 */
export function forgetSession(queryClient: QueryClient) {
	queryClient.setQueryData(meQueryKey, null);
	queryClient.removeQueries({
		predicate: (query) => query.queryKey[0] !== meQueryKey[0],
	});
}
