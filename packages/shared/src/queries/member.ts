import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { unwrap } from "../api";
import { useApi } from "../api-context";

export const memberKeys = {
	me: ["member", "me"] as const,
	card: ["member", "card"] as const,
	events: ["member", "events"] as const,
	billing: ["member", "billing"] as const,
	polls: ["member", "polls"] as const,
	benefits: ["member", "benefits"] as const,
	photos: ["member", "photos"] as const,
	documents: ["member", "documents"] as const,
};

export const useMemberProfile = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.me,
		queryFn: () => unwrap(api.GET("/api/member/me")),
	});
};

/** "Vou / Talvez / Não vou" (a API também aceita `null` no tipo, mas só grava uma das três). */
export type RsvpChoice = NonNullable<Schemas["RsvpAnswer"]>;

/** Próximos eventos com a resposta do sócio e o próximo jogo em destaque. */
export const useMemberEvents = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.events,
		queryFn: () => unwrap(api.GET("/api/member/events")),
	});
};

/** Grava a resposta e recarrega "meus embarques". O aviso de sucesso ou erro fica com cada tela. */
export const useSetRsvp = (options?: { onSuccess?: () => void }) => {
	const api = useApi();
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: ({ id, answer }: { id: string; answer: RsvpChoice }) =>
			unwrap(
				api.PUT("/api/member/events/{id}/rsvp", {
					params: { path: { id } },
					body: { answer },
				}),
			),
		onSuccess: async () => {
			await queryClient.invalidateQueries({ queryKey: memberKeys.events });
			options?.onSuccess?.();
		},
	});
};

/** Votações abertas e encerradas, com o resultado quando a regra da votação deixa ver. */
export const useMemberPolls = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.polls,
		queryFn: () => unwrap(api.GET("/api/member/polls")),
	});
};

/** Vota numa opção. Cada tela decide o que mostrar depois (o voto não se muda). */
export const useVote = (
	pollId: string,
	options?: { onSuccess?: (optionId: string) => void },
) => {
	const api = useApi();
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (optionId: string) =>
			unwrap(
				api.POST("/api/member/polls/{id}/vote", {
					params: { path: { id: pollId } },
					body: { optionId },
				}),
			),
		onSuccess: async (_, optionId) => {
			await queryClient.invalidateQueries({ queryKey: memberKeys.polls });
			options?.onSuccess?.(optionId);
		},
	});
};

export const useMemberBenefits = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.benefits,
		queryFn: () => unwrap(api.GET("/api/member/benefits")),
	});
};

/** Fotos em que o sócio foi marcado. */
export const useMyPhotos = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.photos,
		queryFn: () => unwrap(api.GET("/api/member/photos")),
	});
};

export const useUntagPhoto = () => {
	const api = useApi();
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (photoId: string) =>
			unwrap(
				api.DELETE("/api/member/photos/{photoId}/tag", {
					params: { path: { photoId } },
				}),
			),
		onSuccess: () =>
			queryClient.invalidateQueries({ queryKey: memberKeys.photos }),
	});
};

export const useMemberDocuments = () => {
	const api = useApi();
	return useQuery({
		queryKey: memberKeys.documents,
		queryFn: () => unwrap(api.GET("/api/member/documents")),
	});
};
