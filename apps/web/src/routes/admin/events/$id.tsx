import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import {
	EventForm,
	eventToForm,
	formToRequest,
} from "#/features/admin/events/EventForm";
import { FixtureLinkCard } from "#/features/admin/events/FixtureLinkCard";
import { useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { api, unwrap } from "#/lib/api";

export const Route = createFileRoute("/admin/eventos/$id")({
	component: EditEvent,
});

function EditEvent() {
	const { id } = Route.useParams();
	const navigate = useNavigate();
	const queryClient = useQueryClient();
	const me = useMe();

	const event = useQuery({
		queryKey: ["events", "detail", id],
		queryFn: () =>
			unwrap(api.GET("/api/admin/events/{id}", { params: { path: { id } } })),
	});
	const refresh = () => queryClient.invalidateQueries({ queryKey: ["events"] });

	const update = useMutation({
		mutationFn: (values: Parameters<typeof formToRequest>[0]) =>
			unwrap(
				api.PUT("/api/admin/events/{id}", {
					params: { path: { id } },
					body: { ...formToRequest(values), version: event.data?.version ?? 0 },
				}),
			),
		onSuccess: refresh,
		meta: { success: "Alterações salvas." },
	});
	const setPublished = useMutation({
		mutationFn: (publish: boolean) =>
			unwrap(
				publish
					? api.POST("/api/admin/events/{id}/publish", {
							params: { path: { id } },
						})
					: api.POST("/api/admin/events/{id}/unpublish", {
							params: { path: { id } },
						}),
			),
		onSuccess: refresh,
		meta: {
			success: (_, publish) =>
				publish ? "Evento publicado no site." : "Evento fora do site.",
		},
	});
	const remove = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/events/{id}", { params: { path: { id } } }),
			),
		onSuccess: async () => {
			await refresh();
			await navigate({ to: "/admin/eventos" });
		},
		meta: { success: "Evento excluído." },
	});

	if (event.isPending) return <PageLoader />;
	if (event.isError)
		return <LoadError query={event}>Evento não encontrado.</LoadError>;

	const isAdmin = me.data?.roles.includes("admin");
	const published = event.data.isPublished;

	return (
		<div className={styles.page}>
			<PageHeader
				title={event.data.title}
				subtitle={
					published ? "No ar no site." : "Rascunho: não aparece no site."
				}
				actions={
					<>
						<AdminButton
							variant={published ? "secondary" : "primary"}
							busy={setPublished.isPending}
							busyLabel={published ? "Tirando…" : "Publicando…"}
							onClick={() => setPublished.mutate(!published)}
						>
							{published ? "Tirar do site" : "Publicar no site"}
						</AdminButton>
						{isAdmin && (
							<AdminButton
								variant="danger"
								busy={remove.isPending}
								busyLabel="Excluindo…"
								onClick={() =>
									confirm("Excluir este evento de vez?") && remove.mutate()
								}
							>
								Excluir
							</AdminButton>
						)}
					</>
				}
			/>
			{event.data.kind === "match" && (
				<FixtureLinkCard
					eventId={id}
					version={event.data.version}
					fixtureId={event.data.fixtureId}
				/>
			)}
			<EventForm
				key={`${event.data.version}-${event.data.fixtureId}`}
				initial={eventToForm(event.data)}
				isNew={false}
				saving={update.isPending}
				error={update.error ?? setPublished.error ?? remove.error}
				onSubmit={(values) => update.mutate(values)}
			/>
		</div>
	);
}
