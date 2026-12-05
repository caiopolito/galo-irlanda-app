import type { Schemas } from "@galo/api-client";
import { ApiError, memberKeys, unwrap, useApi } from "@galo/shared";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { meKey } from "./me";
import { forget, save, startingFromSaved } from "./offline";
import { readToken } from "./session";

/** Carteirinha do sócio, com cópia no aparelho; `null` quando a conta não tem (mais) carteirinha. */
export function useMemberCard() {
	const api = useApi();
	const queryClient = useQueryClient();
	return useQuery({
		queryKey: memberKeys.card,
		queryFn: async () => {
			const token = await readToken();
			if (!token) return null;
			try {
				const card = await unwrap(api.GET("/api/member/card"));
				if (token === (await readToken())) await save("card", card);
				return card;
			} catch (error) {
				// Recusa da API não é falta de rede: a cópia deixa de valer.
				if (
					!(error instanceof ApiError) ||
					![401, 403, 404].includes(error.status)
				)
					throw error;
				forget("card");
				await queryClient.invalidateQueries({ queryKey: meKey });
				return null;
			}
		},
		retry: 1,
		...startingFromSaved<Schemas["GetMemberCardResponse"] | null>("card"),
	});
}
