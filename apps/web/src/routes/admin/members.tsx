import {
	keepPreviousData,
	useMutation,
	useQuery,
	useQueryClient,
} from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { SkeletonRows } from "#/components/feedback/Skeleton";
import { StatusPill, type StatusTone } from "#/components/ui/StatusPill";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { inputClass } from "#/features/admin/ui/Field";
import { formatDate } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/members")({ component: Members });

const STATUS: Record<string, { label: string; tone: StatusTone }> = {
	active: {
		get label() {
			return m.adm_sub_active();
		},
		tone: "confirmed",
	},
	trialing: {
		get label() {
			return m.adm_sub_trial();
		},
		tone: "confirmed",
	},
	past_due: {
		get label() {
			return m.adm_sub_late();
		},
		tone: "boarding",
	},
	unpaid: {
		get label() {
			return m.adm_sub_open();
		},
		tone: "boarding",
	},
	canceled: {
		get label() {
			return m.adm_cancelled();
		},
		tone: "pending",
	},
	none: {
		get label() {
			return m.adm_sub_none();
		},
		tone: "pending",
	},
};

function Members() {
	const queryClient = useQueryClient();
	const [search, setSearch] = useState("");
	const [page, setPage] = useState(1);
	const members = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["members", search, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/members", {
					params: { query: { search: search || undefined, Page: page } },
				}),
			),
	});
	const reissue = useMutation({
		mutationFn: (userId: string) =>
			unwrap(
				api.POST("/api/admin/members/{userId}/reissue-card", {
					params: { path: { userId } },
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["members"] }),
		meta: { success: m.adm_card_reissued() },
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_members()} subtitle={m.adm_members_sub()} />
			{members.isError && <LoadError query={members} />}
			<input
				className={inputClass(false)}
				placeholder={m.adm_member_search()}
				value={search}
				onChange={(e) => {
					setSearch(e.target.value);
					setPage(1);
				}}
				style={{ maxWidth: 420 }}
			/>
			<div className={styles.tableWrap} aria-busy={members.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_number()}</th>
							<th scope="col">{m.adm_member()}</th>
							<th scope="col">{m.adm_city()}</th>
							<th scope="col">{m.adm_fee()}</th>
							<th scope="col">{m.adm_since()}</th>
							<th scope="col" />
						</tr>
					</thead>
					<tbody>
						{members.isPending && <SkeletonRows columns={6} />}
						{members.data?.items.map((member) => {
							const status = STATUS[member.status] ?? {
								label: member.status,
								tone: "muted" as const,
							};
							return (
								<tr key={member.userId}>
									<td>
										<strong>
											{String(member.memberNumber).padStart(4, "0")}
										</strong>
									</td>
									<td>
										{member.fullName}
										<div className={styles.muted}>{member.email}</div>
									</td>
									<td>{member.cityCode}</td>
									<td>
										<StatusPill tone={status.tone} size="sm">
											{status.label}
										</StatusPill>
										{member.interval && (
											<div className={styles.muted}>
												{member.interval === "year"
													? m.adm_yearly()
													: m.adm_monthly()}
											</div>
										)}
										{member.paidUntil && (
											<div className={styles.muted}>
												{m.adm_paid_until({
													date: formatDate(member.paidUntil),
												})}
											</div>
										)}
									</td>
									<td className={styles.muted}>
										{formatDate(member.joinedAt)}
									</td>
									<td>
										<AdminButton
											variant="ghost"
											busy={
												reissue.isPending && reissue.variables === member.userId
											}
											busyLabel={m.adm_reissuing()}
											disabled={reissue.isPending}
											onClick={() =>
												confirm(
													m.adm_confirm_reissue({ name: member.fullName }),
												) && reissue.mutate(member.userId)
											}
										>
											{m.adm_reissue()}
										</AdminButton>
									</td>
								</tr>
							);
						})}
					</tbody>
				</table>
				{members.data?.items.length === 0 && (
					<p className={styles.empty}>{m.adm_no_members()}</p>
				)}
			</div>
			{members.data && (
				<Pager
					page={members.data.page}
					pageSize={members.data.pageSize}
					total={members.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}
