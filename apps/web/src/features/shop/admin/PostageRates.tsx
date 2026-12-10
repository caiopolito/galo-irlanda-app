import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { toCents, toEuros } from "#/features/shop/euros";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

/** O frete por faixa de peso. Sem nenhuma faixa, a loja só oferece retirada. */
export function PostageRates() {
	const settings = useQuery({
		queryKey: ["shop", "admin", "settings"],
		queryFn: () => unwrap(api.GET("/api/admin/shop/settings")),
	});
	return (
		<section className={styles.card}>
			<h2 className={styles.cardTitle}>{m.adm_postage()}</h2>
			<p className={styles.hint}>{m.adm_postage_hint()}</p>
			{settings.isPending && <Skeleton />}
			{settings.isError && <LoadError query={settings} />}
			{settings.data && <Rates rates={settings.data.shippingRates} />}
		</section>
	);
}

function Rates({ rates }: { rates: Schemas["ShopSettingsRate"][] }) {
	const queryClient = useQueryClient();
	const [rows, setRows] = useState(() =>
		rates.map((r) => ({
			key: crypto.randomUUID(),
			grams: r.maxGrams.toString(),
			price: toEuros(r.priceCents),
		})),
	);
	const set = (key: string, change: { grams?: string; price?: string }) =>
		setRows((all) => all.map((r) => (r.key === key ? { ...r, ...change } : r)));
	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/shop/settings", {
					body: {
						shippingRates: rows.map((r) => ({
							maxGrams: Number(r.grams),
							priceCents: toCents(r.price) ?? 0,
						})),
					},
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["shop"] }),
		meta: { success: m.adm_postage_saved(), inlineError: true },
	});
	const error = save.error instanceof ApiError ? save.error : null;
	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.page} onSubmit={submit}>
			{error && <Notice tone="error">{error.summary}</Notice>}
			{rows.map((row) => (
				<div key={row.key} className={styles.form}>
					<Field label={m.adm_postage_up_to()}>
						{(id) => (
							<input
								id={id}
								type="number"
								required
								min={1}
								max={30000}
								className={inputClass(false)}
								value={row.grams}
								onChange={(e) => set(row.key, { grams: e.target.value })}
							/>
						)}
					</Field>
					<Field label={m.adm_postage_price()}>
						{(id) => (
							<input
								id={id}
								required
								inputMode="decimal"
								pattern="\d+([.,]\d{1,2})?"
								className={inputClass(false)}
								value={row.price}
								onChange={(e) => set(row.key, { price: e.target.value })}
							/>
						)}
					</Field>
					<div className={styles.actions}>
						<AdminButton
							variant="ghost"
							onClick={() =>
								setRows((all) => all.filter((r) => r.key !== row.key))
							}
						>
							{m.adm_remove()}
						</AdminButton>
					</div>
				</div>
			))}
			<div className={styles.actions}>
				<AdminButton
					disabled={rows.length >= 10}
					onClick={() =>
						setRows((all) => [
							...all,
							{ key: crypto.randomUUID(), grams: "", price: "" },
						])
					}
				>
					{m.adm_postage_add()}
				</AdminButton>
				<AdminButton
					type="submit"
					variant="primary"
					busy={save.isPending}
					busyLabel={m.adm_saving()}
				>
					{m.adm_save()}
				</AdminButton>
			</div>
		</form>
	);
}
