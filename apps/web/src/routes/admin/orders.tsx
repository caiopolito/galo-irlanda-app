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
import { selectClass } from "#/features/admin/ui/Field";
import { formatDate } from "#/features/admin/ui/labels";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { ORDER_STATUS, ORDER_TONE } from "#/features/shop/labels";
import { api, unwrap } from "#/lib/api";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/orders")({ component: Orders });

type Order = Schemas["ListOrdersItem"];

const FILTERS = [
	{ label: m.adm_to_deliver, status: "paid" },
	{ label: m.adm_delivered_pl, status: "fulfilled" },
	{ label: m.adm_refunded_pl, status: "refunded" },
	{ label: m.adm_all, status: undefined },
] as const;

function Orders() {
	const queryClient = useQueryClient();
	const [status, setStatus] = useState<Schemas["OrderStatus"] | undefined>(
		"paid",
	);
	const [delivery, setDelivery] = useState<Schemas["DeliveryMethod"] | "">("");
	const [page, setPage] = useState(1);
	const orders = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["shop", "admin", "orders", status ?? "all", delivery, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/shop/orders", {
					params: {
						query: { status, delivery: delivery || undefined, Page: page },
					},
				}),
			),
	});
	const change = useMutation({
		mutationFn: ({ order, to }: { order: Order; to: Schemas["OrderStatus"] }) =>
			unwrap(
				api.PUT("/api/admin/shop/orders/{id}/status", {
					params: { path: { id: order.id } },
					body: { status: to, version: order.version },
				}),
			),
		// Também depois de erro: um conflito quer dizer que a lista está velha.
		onSettled: () => queryClient.invalidateQueries({ queryKey: ["shop"] }),
		meta: { success: m.adm_order_saved() },
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_orders()} subtitle={m.adm_orders_sub()} />
			{orders.isError && <LoadError query={orders} />}
			<div className={styles.actions}>
				{FILTERS.map((filter) => (
					<AdminButton
						key={filter.status ?? "all"}
						selected={status === filter.status}
						aria-pressed={status === filter.status}
						onClick={() => {
							setStatus(filter.status);
							setPage(1);
						}}
					>
						{filter.label()}
					</AdminButton>
				))}
				<select
					className={selectClass(false)}
					style={{ maxWidth: 220 }}
					aria-label={m.adm_delivery()}
					value={delivery}
					onChange={(e) => {
						setDelivery(e.target.value as Schemas["DeliveryMethod"] | "");
						setPage(1);
					}}
				>
					<option value="">{m.adm_any_delivery()}</option>
					<option value="pickup">{m.shop_pickup()}</option>
					<option value="post">{m.shop_by_post()}</option>
				</select>
			</div>
			<div className={styles.tableWrap} aria-busy={orders.isPlaceholderData}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_number()}</th>
							<th scope="col">{m.adm_customer()}</th>
							<th scope="col">{m.adm_items()}</th>
							<th scope="col">{m.adm_delivery()}</th>
							<th scope="col">{m.shop_total()}</th>
							<th scope="col" />
						</tr>
					</thead>
					<tbody>
						{orders.isPending && <SkeletonRows columns={6} />}
						{orders.data?.items.map((order) => (
							<tr key={order.id}>
								<td>
									<strong>{order.number}</strong>
									{order.paidAt && (
										<div className={styles.muted}>
											{formatDate(order.paidAt)}
										</div>
									)}
								</td>
								<td>
									{order.customerName}
									<div className={styles.muted}>
										{order.email}
										{order.phone && ` · ${order.phone}`}
									</div>
								</td>
								<td>
									{order.items.map((item) => (
										<div key={`${item.productName}-${item.variantLabel}`}>
											{item.quantity} × {item.productName} ({item.variantLabel})
										</div>
									))}
								</td>
								<td>
									{order.delivery === "pickup" ? (
										m.shop_pickup()
									) : (
										<address
											style={{ fontStyle: "normal", whiteSpace: "pre-line" }}
										>
											{[
												order.shippingName,
												order.addressLine1,
												order.addressLine2,
												order.town,
												order.county,
												order.eircode,
											]
												.filter(Boolean)
												.join("\n")}
										</address>
									)}
								</td>
								<td>
									<div>{formatMoney(order.totalCents)}</div>
									<StatusPill tone={ORDER_TONE[order.status]} size="sm">
										{ORDER_STATUS[order.status]}
									</StatusPill>
								</td>
								<td>
									<Actions
										order={order}
										disabled={change.isPending}
										onChange={(to) => change.mutate({ order, to })}
									/>
								</td>
							</tr>
						))}
					</tbody>
				</table>
				{orders.data?.items.length === 0 && (
					<p className={styles.empty}>{m.adm_no_orders()}</p>
				)}
			</div>
			{orders.data && (
				<Pager
					page={orders.data.page}
					pageSize={orders.data.pageSize}
					total={orders.data.total}
					onPage={setPage}
				/>
			)}
		</div>
	);
}

/** Entregar, desfazer e marcar reembolso. O dinheiro é devolvido no painel do Stripe. */
function Actions({
	order,
	disabled,
	onChange,
}: {
	order: Order;
	disabled: boolean;
	onChange: (to: Schemas["OrderStatus"]) => void;
}) {
	if (order.status !== "paid" && order.status !== "fulfilled") return null;
	const delivered = order.status === "fulfilled";
	return (
		<div className={styles.actions}>
			<AdminButton
				variant={delivered ? "ghost" : "primary"}
				disabled={disabled}
				onClick={() => onChange(delivered ? "paid" : "fulfilled")}
			>
				{delivered ? m.adm_undo() : m.adm_mark_delivered()}
			</AdminButton>
			<AdminButton
				variant="danger"
				disabled={disabled}
				onClick={() =>
					confirm(m.adm_confirm_refund({ number: order.number })) &&
					onChange("refunded")
				}
			>
				{m.adm_mark_refunded()}
			</AdminButton>
		</div>
	);
}
