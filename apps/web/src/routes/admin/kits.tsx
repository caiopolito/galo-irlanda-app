import type { Schemas } from "@galo/api-client";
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
import { StatusPill } from "#/components/ui/StatusPill";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { inputClass } from "#/features/admin/ui/Field";
import { formatDate } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { api, unwrap } from "#/lib/api";

export const Route = createFileRoute("/admin/kits")({ component: Kits });

const FILTERS = [
	{ label: "A entregar", delivered: false },
	{ label: "Entregues", delivered: true },
	{ label: "Todos", delivered: undefined },
] as const;

function Kits() {
	const queryClient = useQueryClient();
	const [delivered, setDelivered] = useState<boolean | undefined>(false);
	const [search, setSearch] = useState("");
	const [page, setPage] = useState(1);
	const kits = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["kits", delivered ?? "all", search, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/kits", {
					params: {
						query: { delivered, search: search || undefined, Page: page },
					},
				}),
			),
	});
	const delivery = useMutation({
		mutationFn: ({
			kit,
			done,
		}: {
			kit: Schemas["ListKitOrdersItem"];
			done: boolean;
		}) =>
			unwrap(
				api.PUT("/api/admin/kits/{id}/delivery", {
					params: { path: { id: kit.id } },
					body: { delivered: done, version: kit.version },
				}),
			),
		// Também depois de erro: um conflito quer dizer que a lista está velha.
		onSettled: () => queryClient.invalidateQueries({ queryKey: ["kits"] }),
		meta: {
			success: (_data, variables) =>
				(variables as { done: boolean }).done
					? "Kit marcado como entregue."
					: "Entrega desfeita.",
		},
	});

	return (
		<div className={styles.page}>
			<PageHeader
				title="Kits"
				subtitle="Kits de boas-vindas pagos. Entregou em mãos? Marque aqui."
			/>
			{kits.isError && <LoadError query={kits} />}
			<div className={styles.actions}>
				{FILTERS.map((filter) => (
					<AdminButton
						key={filter.label}
						selected={delivered === filter.delivered}
						aria-pressed={delivered === filter.delivered}
						onClick={() => {
							setDelivered(filter.delivered);
							setPage(1);
						}}
					>
						{filter.label}
					</AdminButton>
				))}
				<input
					className={inputClass(false)}
					aria-label="Buscar sócio"
					placeholder="Buscar por nome, e-mail ou número"
					value={search}
					onChange={(e) => {
						setSearch(e.target.value);
						setPage(1);
					}}
					style={{ maxWidth: 360 }}
				/>
			</div>
			<div className={styles.tableWrap} aria-busy={kits.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">Nº</th>
							<th scope="col">Sócio</th>
							<th scope="col">Cidade</th>
							<th scope="col">Pago em</th>
							<th scope="col">Entrega</th>
							<th scope="col" />
						</tr>
					</thead>
					<tbody>
						{kits.isPending && <SkeletonRows columns={6} />}
						{kits.data?.items.map((kit) => {
							const busy =
								delivery.isPending && delivery.variables.kit.id === kit.id;
							return (
								<tr key={kit.id}>
									<td>
										<strong>{String(kit.memberNumber).padStart(4, "0")}</strong>
									</td>
									<td>
										{kit.fullName}
										<div className={styles.muted}>
											{kit.email}
											{kit.phone && ` · ${kit.phone}`}
										</div>
									</td>
									<td>{kit.cityCode}</td>
									<td className={styles.muted}>
										{formatDate(kit.purchasedAt)}
									</td>
									<td>
										<StatusPill
											tone={kit.deliveredAt ? "confirmed" : "boarding"}
											size="sm"
										>
											{kit.deliveredAt ? "Entregue" : "A entregar"}
										</StatusPill>
										{kit.deliveredAt && (
											<div className={styles.muted}>
												{formatDate(kit.deliveredAt)}
												{kit.deliveredByName && ` por ${kit.deliveredByName}`}
											</div>
										)}
									</td>
									<td>
										<AdminButton
											variant={kit.deliveredAt ? "ghost" : "primary"}
											busy={busy}
											busyLabel="Salvando…"
											disabled={delivery.isPending}
											onClick={() => {
												if (!kit.deliveredAt)
													delivery.mutate({ kit, done: true });
												else if (
													confirm(
														`Desfazer a entrega do kit de ${kit.fullName}?`,
													)
												)
													delivery.mutate({ kit, done: false });
											}}
										>
											{kit.deliveredAt ? "Desfazer" : "Marcar como entregue"}
										</AdminButton>
									</td>
								</tr>
							);
						})}
					</tbody>
				</table>
				{kits.data?.items.length === 0 && (
					<p className={styles.empty}>
						{delivered === false && !search
							? "Nenhum kit esperando entrega."
							: "Nenhum kit encontrado."}
					</p>
				)}
			</div>
			{kits.data && (
				<Pager
					page={kits.data.page}
					pageSize={kits.data.pageSize}
					total={kits.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}
