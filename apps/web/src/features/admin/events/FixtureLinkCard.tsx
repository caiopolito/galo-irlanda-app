import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { FixturePicker } from "./FixturePicker";

interface FixtureLinkCardProps {
	eventId: string;
	version: number;
	fixtureId: string | null;
}

/** Liga o evento ao calendário de jogos (ADR 0020) ou solta, para editar à mão. */
export function FixtureLinkCard({
	eventId,
	version,
	fixtureId,
}: FixtureLinkCardProps) {
	const queryClient = useQueryClient();
	const [chosen, setChosen] = useState("");
	const refresh = async () => {
		await queryClient.invalidateQueries({ queryKey: ["events"] });
		await queryClient.invalidateQueries({ queryKey: ["fixtures"] });
	};

	const link = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/events/{id}/fixture", {
					params: { path: { id: eventId } },
					body: { fixtureId: chosen, version },
				}),
			),
		onSuccess: async () => {
			setChosen("");
			await refresh();
		},
		meta: { success: "Evento vinculado ao calendário." },
	});
	const unlink = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/events/{id}/fixture", {
					params: { path: { id: eventId } },
				}),
			),
		onSuccess: refresh,
		meta: { success: "Evento desvinculado." },
	});
	const error = link.error ?? unlink.error;
	const apiError = error instanceof ApiError ? error : null;

	return (
		<section className={styles.card}>
			<h2 className={styles.cardTitle}>Calendário de jogos</h2>
			{apiError && (
				<Notice tone="error">
					{apiError.field("fixtureId") ?? apiError.summary}
				</Notice>
			)}
			{fixtureId ? (
				<div className={styles.form}>
					<p className={styles.muted}>
						Horário, adversário e campeonato vêm do calendário e se atualizam
						sozinhos (jogo adiado ou cancelado também). Para editar esses campos
						à mão, desvincule.
					</p>
					<AdminButton
						variant="secondary"
						busy={unlink.isPending}
						busyLabel="Desvinculando…"
						onClick={() => unlink.mutate()}
					>
						Desvincular do calendário
					</AdminButton>
				</div>
			) : (
				<div className={styles.form}>
					<FixturePicker
						label="Vincular a um jogo"
						hint="Pega horário, adversário e campeonato do calendário. O título e o resto ficam como estão."
						value={chosen}
						onChange={(fixture) => setChosen(fixture?.id ?? "")}
					/>
					<AdminButton
						variant="primary"
						disabled={chosen === ""}
						busy={link.isPending}
						busyLabel="Vinculando…"
						onClick={() => link.mutate()}
					>
						Vincular
					</AdminButton>
				</div>
			)}
		</section>
	);
}
