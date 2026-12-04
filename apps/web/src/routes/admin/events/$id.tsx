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
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/events/$id")({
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
		meta: { success: m.adm_changes_saved() },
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
				publish ? m.adm_event_published() : m.adm_event_hidden(),
		},
	});
	const remove = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/events/{id}", { params: { path: { id } } }),
			),
		onSuccess: async () => {
			await refresh();
			await navigate({ to: "/admin/events" });
		},
		meta: { success: m.adm_event_deleted() },
	});

	if (event.isPending) return <PageLoader />;
	if (event.isError)
		return <LoadError query={event}>{m.adm_event_missing()}</LoadError>;

	const isAdmin = me.data?.roles.includes("admin");
	const published = event.data.isPublished;

	return (
		<div className={styles.page}>
			<PageHeader
				title={event.data.title}
				subtitle={published ? m.adm_live() : m.adm_draft_hidden()}
				actions={
					<>
						<AdminButton
							variant={published ? "secondary" : "primary"}
							busy={setPublished.isPending}
							busyLabel={published ? m.adm_removing() : m.adm_publishing()}
							onClick={() => setPublished.mutate(!published)}
						>
							{published ? m.adm_unpublish() : m.adm_publish_on_site()}
						</AdminButton>
						{isAdmin && (
							<AdminButton
								variant="danger"
								busy={remove.isPending}
								busyLabel={m.adm_deleting()}
								onClick={() =>
									confirm(m.adm_confirm_delete_event()) && remove.mutate()
								}
							>
								{m.adm_delete()}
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
