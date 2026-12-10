import type { Schemas } from "@galo/api-client";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { formatDateTime } from "#/features/admin/ui/labels";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { fromZonedInput } from "#/lib/time";
import { m } from "#/paraglide/messages.js";

/** O lote do produto sob encomenda: abrir, prorrogar uma vez, fechar ou cancelar. */
export function BatchPanel({
	product,
}: {
	product: Schemas["ListProductsItem"];
}) {
	const { batch } = product;
	return (
		<section className={styles.page}>
			<h3 className={styles.cardTitle}>{m.adm_batch()}</h3>
			{batch && (
				<p className={styles.muted} style={{ margin: 0 }}>
					{{
						open: m.adm_batch_open,
						closed: m.adm_batch_closed,
						canceled: m.adm_batch_canceled,
					}[batch.status]()}
					{" · "}
					{m.adm_batch_summary({
						ordered: batch.ordered,
						minimum: batch.minimumQuantity,
						closes: formatDateTime(batch.closesAt),
					})}
				</p>
			)}
			{batch && batch.status !== "canceled" && <BatchActions batch={batch} />}
			{batch?.status !== "open" && <OpenBatch productId={product.id} />}
		</section>
	);
}

function BatchActions({ batch }: { batch: Schemas["ListProductsBatch"] }) {
	const queryClient = useQueryClient();
	const [until, setUntil] = useState("");
	const update = useMutation({
		mutationFn: (change: {
			status: Schemas["BatchStatus"];
			closesAt?: string;
		}) =>
			unwrap(
				api.PUT("/api/admin/shop/batches/{id}", {
					params: { path: { id: batch.id } },
					body: { ...change, version: batch.version },
				}),
			),
		// Também depois de erro: um conflito quer dizer que a tela está velha.
		onSettled: () => queryClient.invalidateQueries({ queryKey: ["shop"] }),
		meta: { success: m.adm_batch_saved() },
	});

	return (
		<>
			{batch.status === "open" && !batch.extended && (
				<form
					className={styles.actions}
					onSubmit={(event) => {
						event.preventDefault();
						update.mutate({
							status: "open",
							closesAt: fromZonedInput(until, "dublin"),
						});
					}}
				>
					<input
						type="datetime-local"
						required
						aria-label={m.adm_batch_new_date()}
						className={inputClass(false)}
						style={{ maxWidth: 240 }}
						value={until}
						onChange={(e) => setUntil(e.target.value)}
					/>
					<AdminButton type="submit" disabled={update.isPending}>
						{m.adm_batch_extend()}
					</AdminButton>
				</form>
			)}
			<div className={styles.actions}>
				{batch.status === "open" && (
					<AdminButton
						disabled={update.isPending}
						onClick={() =>
							confirm(m.adm_batch_confirm_close()) &&
							update.mutate({ status: "closed" })
						}
					>
						{m.adm_batch_close()}
					</AdminButton>
				)}
				<AdminButton
					variant="danger"
					disabled={update.isPending}
					onClick={() =>
						confirm(m.adm_batch_confirm_cancel()) &&
						update.mutate({ status: "canceled" })
					}
				>
					{m.adm_batch_cancel()}
				</AdminButton>
			</div>
		</>
	);
}

function OpenBatch({ productId }: { productId: string }) {
	const queryClient = useQueryClient();
	const [closes, setCloses] = useState("");
	const [minimum, setMinimum] = useState("");
	const open = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/admin/shop/products/{productId}/batches", {
					params: { path: { productId } },
					body: {
						closesAt: fromZonedInput(closes, "dublin"),
						minimumQuantity: Number(minimum),
					},
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["shop"] }),
		meta: { success: m.adm_batch_saved(), inlineError: true },
	});
	const error = open.error instanceof ApiError ? open.error : null;
	const submit = (event: FormEvent) => {
		event.preventDefault();
		open.mutate();
	};

	return (
		<form className={styles.page} onSubmit={submit}>
			{error && <Notice tone="error">{error.summary}</Notice>}
			<div className={styles.form}>
				<Field
					label={m.adm_batch_closes()}
					hint={m.adm_batch_closes_hint()}
					error={error?.field("closesAt")}
				>
					{(id, invalid) => (
						<input
							id={id}
							type="datetime-local"
							required
							className={inputClass(invalid)}
							value={closes}
							onChange={(e) => setCloses(e.target.value)}
						/>
					)}
				</Field>
				<Field
					label={m.adm_batch_minimum()}
					error={error?.field("minimumQuantity")}
				>
					{(id, invalid) => (
						<input
							id={id}
							type="number"
							required
							min={1}
							className={inputClass(invalid)}
							value={minimum}
							onChange={(e) => setMinimum(e.target.value)}
						/>
					)}
				</Field>
			</div>
			<div className={styles.actions}>
				<AdminButton
					type="submit"
					busy={open.isPending}
					busyLabel={m.adm_saving()}
				>
					{m.adm_batch_start()}
				</AdminButton>
			</div>
		</form>
	);
}
