import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { useMe } from "#/features/admin/hooks/useMe";
import {
	PostForm,
	type PostFormValues,
	postFormToRequest,
	postToForm,
} from "#/features/admin/posts/PostForm";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { formatDateTime, POST_STATUS } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { api, unwrap } from "#/lib/api";
import { fromZonedInput } from "#/lib/time";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/posts/$id")({
	component: EditPost,
});

function EditPost() {
	const { id } = Route.useParams();
	const navigate = useNavigate();
	const queryClient = useQueryClient();
	const me = useMe();
	const [scheduleAt, setScheduleAt] = useState("");

	const post = useQuery({
		queryKey: ["posts", "detail", id],
		queryFn: () =>
			unwrap(api.GET("/api/admin/posts/{id}", { params: { path: { id } } })),
	});
	const refresh = () => queryClient.invalidateQueries({ queryKey: ["posts"] });
	const path = { params: { path: { id } } };

	const update = useMutation({
		mutationFn: (values: PostFormValues) =>
			unwrap(
				api.PUT("/api/admin/posts/{id}", {
					...path,
					body: {
						...postFormToRequest(values),
						version: post.data?.version ?? 0,
					},
				}),
			),
		onSuccess: refresh,
		meta: { success: m.adm_changes_saved() },
	});
	const publish = useMutation({
		mutationFn: (publishAt: string | null) =>
			unwrap(
				api.POST("/api/admin/posts/{id}/publish", {
					...path,
					body: { publishAt },
				}),
			),
		onSuccess: refresh,
		meta: {
			success: (_, publishAt) =>
				publishAt ? m.adm_post_scheduled() : m.adm_post_published(),
		},
	});
	const unpublish = useMutation({
		mutationFn: () => unwrap(api.POST("/api/admin/posts/{id}/unpublish", path)),
		onSuccess: refresh,
		meta: { success: m.adm_post_to_draft() },
	});
	const archive = useMutation({
		mutationFn: () => unwrap(api.POST("/api/admin/posts/{id}/archive", path)),
		onSuccess: refresh,
		meta: { success: m.adm_post_archived() },
	});
	const remove = useMutation({
		mutationFn: () => unwrap(api.DELETE("/api/admin/posts/{id}", path)),
		onSuccess: async () => {
			await queryClient.invalidateQueries({ queryKey: ["posts"] });
			await navigate({ to: "/admin/posts" });
		},
		meta: { success: m.adm_post_deleted() },
	});

	if (post.isPending) return <PageLoader />;
	if (post.isError)
		return <LoadError query={post}>{m.adm_post_missing()}</LoadError>;

	const { status, publishedAt } = post.data;
	const scheduled =
		status === "published" &&
		publishedAt &&
		new Date(publishedAt).getTime() > Date.now();
	const subtitle = scheduled
		? m.adm_scheduled_for({ date: formatDateTime(publishedAt) })
		: status === "published" && publishedAt
			? m.adm_published_at({ date: formatDateTime(publishedAt) })
			: POST_STATUS[status];

	return (
		<div className={styles.page}>
			<PageHeader
				title={post.data.title}
				subtitle={subtitle}
				actions={
					me.data?.roles.includes("admin") && (
						<AdminButton
							variant="danger"
							busy={remove.isPending}
							busyLabel={m.adm_deleting()}
							onClick={() =>
								confirm(m.adm_confirm_delete_post()) && remove.mutate()
							}
						>
							{m.adm_delete()}
						</AdminButton>
					)
				}
			/>

			<section className={styles.card}>
				<h2 className={styles.cardTitle}>{m.adm_publication()}</h2>
				<div className={styles.actions}>
					{status !== "published" || scheduled ? (
						<AdminButton
							variant="primary"
							busy={publish.isPending && publish.variables === null}
							disabled={publish.isPending}
							busyLabel={m.adm_publishing()}
							onClick={() => publish.mutate(null)}
						>
							{m.adm_publish_now()}
						</AdminButton>
					) : (
						<AdminButton
							busy={unpublish.isPending}
							busyLabel={m.adm_returning()}
							onClick={() => unpublish.mutate()}
						>
							{m.adm_to_draft()}
						</AdminButton>
					)}
					{status !== "archived" && (
						<AdminButton
							busy={archive.isPending}
							busyLabel={m.adm_archiving()}
							onClick={() => archive.mutate()}
						>
							{m.adm_archive()}
						</AdminButton>
					)}
				</div>
				<div className={styles.form}>
					<Field label={m.adm_schedule_for()}>
						{(fieldId) => (
							<input
								id={fieldId}
								type="datetime-local"
								className={inputClass(false)}
								value={scheduleAt}
								onChange={(e) => setScheduleAt(e.target.value)}
							/>
						)}
					</Field>
					<div className={styles.field} style={{ justifyContent: "flex-end" }}>
						<AdminButton
							disabled={!scheduleAt || publish.isPending}
							busy={publish.isPending && publish.variables !== null}
							busyLabel={m.adm_scheduling()}
							onClick={() =>
								publish.mutate(fromZonedInput(scheduleAt, "dublin"))
							}
						>
							{m.adm_schedule()}
						</AdminButton>
					</div>
				</div>
			</section>

			<PostForm
				key={post.data.version}
				initial={postToForm(post.data)}
				submitLabel={m.adm_save_changes()}
				saving={update.isPending}
				error={update.error}
				onSubmit={(values) => update.mutate(values)}
			/>
		</div>
	);
}
