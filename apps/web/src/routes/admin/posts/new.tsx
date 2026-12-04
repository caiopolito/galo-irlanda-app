import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import {
	emptyPost,
	PostForm,
	type PostFormValues,
	postFormToRequest,
} from "#/features/admin/posts/PostForm";
import styles from "#/features/admin/ui/admin.module.css";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/posts/new")({
	component: NewPost,
});

function NewPost() {
	const navigate = useNavigate();
	const queryClient = useQueryClient();
	const create = useMutation({
		mutationFn: (values: PostFormValues) =>
			unwrap(api.POST("/api/admin/posts", { body: postFormToRequest(values) })),
		onSuccess: async (created) => {
			await queryClient.invalidateQueries({ queryKey: ["posts"] });
			await navigate({ to: "/admin/posts/$id", params: { id: created.id } });
		},
		meta: { success: m.adm_draft_saved() },
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_new_post()} subtitle={m.adm_post_draft_sub()} />
			<PostForm
				initial={emptyPost}
				submitLabel={m.adm_save_draft()}
				saving={create.isPending}
				error={create.error}
				onSubmit={(values) => create.mutate(values)}
			/>
		</div>
	);
}
