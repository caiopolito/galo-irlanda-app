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

export const Route = createFileRoute("/admin/members")({ component: Members });

const STATUS: Record<string, { label: string; tone: StatusTone }> = {
	active: { label: "Em dia", tone: "confirmed" },
	trialing: { label: "Em teste", tone: "confirmed" },
	past_due: { label: "Atrasado", tone: "boarding" },
	unpaid: { label: "Em aberto", tone: "boarding" },
	canceled: { label: "Cancelado", tone: "pending" },
	none: { label: "Sem assinatura", tone: "pending" },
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
		meta: { success: "Carteirinha reemitida." },
	});

	return (
		<div className={styles.page}>
			<PageHeader
				title="Sócios"
				subtitle="Quem pagou virou sócio. A situação da mensalidade vem do Stripe."
			/>
			{members.isError && <LoadError query={members} />}
			<input
				className={inputClass(false)}
				placeholder="Buscar por nome, e-mail ou número"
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
							<th scope="col">Nº</th>
							<th scope="col">Sócio</th>
							<th scope="col">Cidade</th>
							<th scope="col">Mensalidade</th>
							<th scope="col">Desde</th>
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
												{member.interval === "year" ? "Anual" : "Mensal"}
											</div>
										)}
										{member.paidUntil && (
											<div className={styles.muted}>
												até {formatDate(member.paidUntil)}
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
											busyLabel="Reemitindo…"
											disabled={reissue.isPending}
											onClick={() =>
												confirm(
													`Reemitir a carteirinha de ${member.fullName}? O QR antigo deixa de valer.`,
												) && reissue.mutate(member.userId)
											}
										>
											Reemitir carteirinha
										</AdminButton>
									</td>
								</tr>
							);
						})}
					</tbody>
				</table>
				{members.data?.items.length === 0 && (
					<p className={styles.empty}>Nenhum sócio encontrado.</p>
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
