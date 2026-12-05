import { ApiError, unwrap, useApi } from "@galo/shared";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { clearToken, readToken } from "./session";

export const meKey = ["me"] as const;

/** Quem está logado no aparelho; `null` sem sessão. Sessão recusada pela API é esquecida. */
export function useMe() {
	const api = useApi();
	return useQuery({
		queryKey: meKey,
		queryFn: async () => {
			if (!(await readToken())) return null;
			try {
				return await unwrap(api.GET("/api/auth/me"));
			} catch (error) {
				if (!(error instanceof ApiError) || error.status !== 401) throw error;
				await clearToken();
				return null;
			}
		},
		retry: 1,
	});
}

export function useSignOut() {
	const api = useApi();
	const queryClient = useQueryClient();
	return useMutation({
		// Sem rede o aparelho sai do mesmo jeito; a sessão no servidor vence sozinha.
		mutationFn: () => unwrap(api.POST("/api/auth/logout")).catch(() => null),
		onSettled: async () => {
			await clearToken();
			queryClient.clear();
		},
	});
}
