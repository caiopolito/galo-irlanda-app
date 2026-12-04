import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";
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
		meta: { success: m.adm_event_linked() },
	});
	const unlink = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/events/{id}/fixture", {
					params: { path: { id: eventId } },
				}),
			),
		onSuccess: refresh,
		meta: { success: m.adm_event_unlinked() },
	});
	const error = link.error ?? unlink.error;
	const apiError = error instanceof ApiError ? error : null;

	return (
		<section className={styles.card}>
			<h2 className={styles.cardTitle}>{m.adm_fixture_calendar()}</h2>
			{apiError && (
				<Notice tone="error">
					{apiError.field("fixtureId") ?? apiError.summary}
				</Notice>
			)}
			{fixtureId ? (
				<div className={styles.form}>
					<p className={styles.muted}>{m.adm_linked_note()}</p>
					<AdminButton
						variant="secondary"
						busy={unlink.isPending}
						busyLabel={m.adm_unlinking()}
						onClick={() => unlink.mutate()}
					>
						{m.adm_unlink()}
					</AdminButton>
				</div>
			) : (
				<div className={styles.form}>
					<FixturePicker
						label={m.adm_link_fixture()}
						hint={m.adm_link_hint()}
						value={chosen}
						onChange={(fixture) => setChosen(fixture?.id ?? "")}
					/>
					<AdminButton
						variant="primary"
						disabled={chosen === ""}
						busy={link.isPending}
						busyLabel={m.adm_linking()}
						onClick={() => link.mutate()}
					>
						{m.adm_link()}
					</AdminButton>
				</div>
			)}
		</section>
	);
}
