import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { SkeletonRows } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { formatDateTime } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/history")({
	component: History,
});

const ENTITY_TYPES: Record<string, string> = {
	get event() {
		return m.adm_nav_events();
	},
	get post() {
		return m.adm_nav_posts();
	},
	get photo() {
		return m.adm_photos();
	},
	get city() {
		return m.adm_cities();
	},
	get venue() {
		return m.adm_venues();
	},
	get milestone() {
		return m.adm_milestones();
	},
	get user() {
		return m.adm_users();
	},
};

const ACTIONS: Record<string, string> = {
	get create() {
		return m.adm_did_create();
	},
	get update() {
		return m.adm_did_update();
	},
	get delete() {
		return m.adm_did_delete();
	},
	get invite() {
		return m.adm_did_invite();
	},
	get role_grant() {
		return m.adm_did_grant();
	},
	get role_revoke() {
		return m.adm_did_revoke();
	},
	get disable() {
		return m.adm_did_disable();
	},
	get enable() {
		return m.adm_did_enable();
	},
};

/** {"title":["antes","depois"]} → "title: antes → depois". */
function describeChanges(changes: string | null) {
	if (!changes) return null;
	try {
		const parsed = JSON.parse(changes) as Record<string, unknown>;
		return Object.entries(parsed).map(([field, value]) =>
			Array.isArray(value) && value.length === 2
				? `${field}: ${String(value[0] ?? "—")} → ${String(value[1] ?? "—")}`
				: `${field}: ${JSON.stringify(value)}`,
		);
	} catch {
		return [changes];
	}
}

function History() {
	const [entityType, setEntityType] = useState<string | undefined>();
	const [page, setPage] = useState(1);
	const history = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["history", entityType, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/history", {
					params: { query: { entityType, Page: page, PageSize: 30 } },
				}),
			),
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_history()} subtitle={m.adm_history_sub()} />
			<div className={styles.segmented}>
				<AdminButton
					selected={!entityType}
					onClick={() => setEntityType(undefined)}
				>
					{m.adm_everything()}
				</AdminButton>
				{Object.entries(ENTITY_TYPES).map(([key, label]) => (
					<AdminButton
						key={key}
						selected={entityType === key}
						onClick={() => {
							setEntityType(key);
							setPage(1);
						}}
					>
						{label}
					</AdminButton>
				))}
			</div>
			{history.isError && (
				<LoadError query={history}>{m.adm_history_failed()}</LoadError>
			)}
			<div className={styles.tableWrap} aria-busy={history.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_when()}</th>
							<th scope="col">{m.adm_who()}</th>
							<th scope="col">{m.adm_what()}</th>
							<th scope="col">{m.adm_changes()}</th>
						</tr>
					</thead>
					<tbody>
						{history.isPending && <SkeletonRows columns={4} />}
						{history.data?.items.map((item) => (
							<tr key={item.id}>
								<td className={styles.muted} style={{ whiteSpace: "nowrap" }}>
									{formatDateTime(item.occurredAt)}
								</td>
								<td>
									{item.actorName ?? (
										<span className={styles.muted}>{m.adm_system()}</span>
									)}
								</td>
								<td>
									{ACTIONS[item.action] ?? item.action}{" "}
									{ENTITY_TYPES[item.entityType]?.toLowerCase() ??
										item.entityType}
								</td>
								<td className={styles.muted} style={{ fontSize: 13 }}>
									{describeChanges(item.changes)?.map((line) => (
										<div key={line}>{line}</div>
									))}
								</td>
							</tr>
						))}
					</tbody>
				</table>
				{history.data?.items.length === 0 && (
					<p className={styles.empty}>{m.adm_nothing()}</p>
				)}
			</div>
			{history.data && (
				<Pager
					page={history.data.page}
					pageSize={history.data.pageSize}
					total={history.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}
