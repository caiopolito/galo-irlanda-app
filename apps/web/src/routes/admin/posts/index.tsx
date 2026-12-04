import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { SkeletonRows } from "#/components/feedback/Skeleton";
import { StatusPill, type StatusTone } from "#/components/ui/StatusPill";
import styles from "#/features/admin/ui/admin.module.css";
import { formatDateTime, POST_STATUS } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/posts/")({
	component: PostsList,
});

function PostsList() {
	const [page, setPage] = useState(1);
	const posts = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["posts", page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/posts", { params: { query: { Page: page } } }),
			),
	});
	const now = Date.now();

	return (
		<div className={styles.page}>
			<PageHeader
				title={m.adm_nav_posts()}
				subtitle={m.adm_posts_sub()}
				actions={
					<Link
						to="/admin/posts/new"
						className={`${styles.button} ${styles.primary}`}
					>
						{m.adm_new_post()}
					</Link>
				}
			/>
			{posts.isError && (
				<LoadError query={posts}>{m.adm_posts_failed()}</LoadError>
			)}
			<div className={styles.tableWrap} aria-busy={posts.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_title()}</th>
							<th scope="col">{m.adm_category()}</th>
							<th scope="col">{m.adm_situation()}</th>
							<th scope="col">{m.adm_publication()}</th>
						</tr>
					</thead>
					<tbody>
						{posts.isPending && <SkeletonRows columns={4} />}
						{posts.data?.items.map((post) => {
							const scheduled =
								post.status === "published" &&
								post.publishedAt &&
								new Date(post.publishedAt).getTime() > now;
							const tone: StatusTone =
								post.status === "published"
									? scheduled
										? "muted"
										: "confirmed"
									: "pending";
							return (
								<tr key={post.id}>
									<td>
										<Link
											to="/admin/posts/$id"
											params={{ id: post.id }}
											className={styles.rowLink}
										>
											{post.title}
										</Link>
									</td>
									<td>
										{post.category ?? <span className={styles.muted}>—</span>}
									</td>
									<td>
										<StatusPill tone={tone} size="sm">
											{scheduled ? m.adm_scheduled() : POST_STATUS[post.status]}
										</StatusPill>
									</td>
									<td className={styles.muted}>
										{post.publishedAt ? formatDateTime(post.publishedAt) : "—"}
									</td>
								</tr>
							);
						})}
					</tbody>
				</table>
				{posts.data?.items.length === 0 && (
					<p className={styles.empty}>{m.adm_no_posts()}</p>
				)}
			</div>
			{posts.data && (
				<Pager
					page={posts.data.page}
					pageSize={posts.data.pageSize}
					total={posts.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}
