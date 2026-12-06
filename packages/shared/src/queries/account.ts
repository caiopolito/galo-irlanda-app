import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { unwrap } from "../api";
import { useApi } from "../api-context";

export const accountKey = ["account"] as const;

export const useAccount = () => {
	const api = useApi();
	return useQuery({
		queryKey: accountKey,
		queryFn: () => unwrap(api.GET("/api/account")),
	});
};

/** Edita o perfil. Quem chama manda o `version` recebido; o aviso e a navegação ficam com a tela. */
export const useUpdateAccount = () => {
	const api = useApi();
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (body: Schemas["UpdateAccountRequest"]) =>
			unwrap(api.PUT("/api/account", { body })),
		onSuccess: () =>
			Promise.all(
				[accountKey, ["me"], ["member"]].map((queryKey) =>
					queryClient.invalidateQueries({ queryKey }),
				),
			),
	});
};

/** O que impede ou custa a exclusão da conta (ADR 0028). Sempre busca de novo. */
export const useAccountDeletion = () => {
	const api = useApi();
	return useQuery({
		queryKey: [...accountKey, "deletion"],
		queryFn: () => unwrap(api.GET("/api/account/deletion")),
		staleTime: 0,
		gcTime: 0,
	});
};

export const useDeleteAccount = () => {
	const api = useApi();
	return useMutation({
		mutationFn: (body: Schemas["DeleteAccountRequest"]) =>
			unwrap(api.POST("/api/account/delete", { body })),
	});
};

/** Cidades da torcida (vêm junto da landing), para escolher no perfil. */
export const useCities = () => {
	const api = useApi();
	return useQuery({
		queryKey: ["landing"],
		queryFn: () => unwrap(api.GET("/api/public/landing")),
		select: (landing) => landing.cities,
	});
};
