import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { SkeletonRows } from "#/components/feedback/Skeleton";
import { StatusPill } from "#/components/ui/StatusPill";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EVENT_KIND, EVENT_STATUS } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { api, unwrap } from "#/lib/api";
import { formatDayMonth, formatDualTime, formatWeekdayShort } from "#/lib/time";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/events/")({
	component: EventsList,
});

const SCOPES = {
	get upcoming() {
		return m.adm_upcoming();
	},
	get past() {
		return m.adm_past();
	},
	get all() {
		return m.adm_all();
	},
} as const;
type Scope = keyof typeof SCOPES;

function EventsList() {
	const [scope, setScope] = useState<Scope>("upcoming");
	const [page, setPage] = useState(1);
	const events = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["events", scope, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/events", {
					params: { query: { scope, Page: page } },
				}),
			),
	});

	return (
		<div className={styles.page}>
			<PageHeader
				title={m.adm_nav_events()}
				subtitle={m.adm_events_sub()}
				actions={
					<Link
						to="/admin/events/new"
						className={`${styles.button} ${styles.primary}`}
					>
						{m.adm_new_event()}
					</Link>
				}
			/>
			<div className={styles.segmented} role="tablist">
				{(Object.keys(SCOPES) as Scope[]).map((key) => (
					<AdminButton
						key={key}
						role="tab"
						aria-selected={scope === key}
						selected={scope === key}
						onClick={() => {
							setScope(key);
							setPage(1);
						}}
					>
						{SCOPES[key]}
					</AdminButton>
				))}
			</div>

			{events.isError && (
				<LoadError query={events}>{m.adm_events_failed()}</LoadError>
			)}
			<div className={styles.tableWrap} aria-busy={events.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_when()}</th>
							<th scope="col">{m.adm_event()}</th>
							<th scope="col">{m.adm_where()}</th>
							<th scope="col">{m.adm_situation()}</th>
							<th scope="col">Site</th>
						</tr>
					</thead>
					<tbody>
						{events.isPending && <SkeletonRows columns={5} />}
						{events.data?.items.map((event) => {
							const start = new Date(event.startsAt);
							return (
								<tr key={event.id}>
									<td>
										<strong>
											{formatWeekdayShort(start, "dublin")}{" "}
											{formatDayMonth(start, "dublin")}
										</strong>
										<div className={styles.muted}>{formatDualTime(start)}</div>
									</td>
									<td>
										<Link
											to="/admin/events/$id"
											params={{ id: event.id }}
											className={styles.rowLink}
										>
											{event.title}
										</Link>
										<div className={styles.muted}>{EVENT_KIND[event.kind]}</div>
									</td>
									<td>
										{event.place} · {event.cityCode}
									</td>
									<td>{EVENT_STATUS[event.status]}</td>
									<td>
										<StatusPill
											tone={event.isPublished ? "confirmed" : "pending"}
											size="sm"
										>
											{event.isPublished ? m.adm_on_air() : m.adm_draft()}
										</StatusPill>
									</td>
								</tr>
							);
						})}
					</tbody>
				</table>
				{events.data?.items.length === 0 && (
					<p className={styles.empty}>{m.adm_no_events()}</p>
				)}
			</div>
			{events.data && (
				<Pager
					page={events.data.page}
					pageSize={events.data.pageSize}
					total={events.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}
