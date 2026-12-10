import type { Schemas } from "@galo/api-client";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EnglishFields } from "#/features/admin/ui/EnglishFields";
import {
	Field,
	inputClass,
	selectClass,
	textareaClass,
} from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { PhotoPicker } from "#/features/admin/ui/PhotoPicker";
import { toCents, toEuros } from "#/features/shop/euros";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

type Product = Schemas["ListProductsItem"];

interface VariantValues {
	key: string;
	id: string | null;
	version: number | null;
	label: string;
	labelEn: string;
	price: string;
	stock: string;
	isActive: boolean;
}

const newVariant = (): VariantValues => ({
	key: crypto.randomUUID(),
	id: null,
	version: null,
	label: "",
	labelEn: "",
	price: "",
	stock: "0",
	isActive: true,
});

const initial = (product: Product | null) => ({
	name: product?.name ?? "",
	nameEn: product?.nameEn ?? "",
	description: product?.description ?? "",
	descriptionEn: product?.descriptionEn ?? "",
	photoId: product?.photoId ?? null,
	kind: product?.kind ?? ("stock" as Schemas["ProductKind"]),
	memberDiscountPercent: product?.memberDiscountPercent.toString() ?? "0",
	weightGrams: product?.weightGrams.toString() ?? "",
	sortOrder: product?.sortOrder.toString() ?? "0",
	isActive: product?.isActive ?? true,
});

const initialVariants = (product: Product | null): VariantValues[] =>
	product?.variants.map((v) => ({
		key: v.id,
		id: v.id,
		version: v.version,
		label: v.label,
		labelEn: v.labelEn ?? "",
		price: toEuros(v.priceCents),
		stock: v.stock.toString(),
		isActive: v.isActive,
	})) ?? [newVariant()];

/** Cria ou edita um produto com as variantes. O tipo não muda depois de criado. */
export function ProductForm({ product }: { product: Product | null }) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState(() => initial(product));
	const [variants, setVariants] = useState(() => initialVariants(product));
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const setVariant = (key: string, change: Partial<VariantValues>) =>
		setVariants((all) =>
			all.map((v) => (v.key === key ? { ...v, ...change } : v)),
		);

	const body = () => ({
		name: values.name,
		nameEn: values.nameEn || null,
		description: values.description || null,
		descriptionEn: values.descriptionEn || null,
		photoId: values.photoId,
		kind: values.kind,
		memberDiscountPercent: Number(values.memberDiscountPercent || 0),
		weightGrams: Number(values.weightGrams || 0),
		sortOrder: Number(values.sortOrder || 0),
		isActive: values.isActive,
		variants: variants.map((v, index) => ({
			id: v.id,
			version: v.version,
			label: v.label,
			labelEn: v.labelEn || null,
			// Valor que não dá para ler vira zero e a API recusa com a mensagem do campo.
			priceCents: toCents(v.price) ?? 0,
			stock: Number(v.stock || 0),
			sortOrder: index,
			isActive: v.isActive,
		})),
	});

	const save = useMutation({
		mutationFn: () =>
			product
				? unwrap(
						api.PUT("/api/admin/shop/products/{id}", {
							params: { path: { id: product.id } },
							body: { ...body(), version: product.version },
						}),
					)
				: unwrap(
						api.POST("/api/admin/shop/products", {
							body: { ...body(), version: null },
						}),
					),
		onSuccess: async () => {
			if (!product) {
				setValues(initial(null));
				setVariants(initialVariants(null));
			}
			await queryClient.invalidateQueries({ queryKey: ["shop"] });
		},
		meta: { success: m.adm_product_saved(), inlineError: true },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.page} onSubmit={submit}>
			{error && <Notice tone="error">{error.summary}</Notice>}
			<div className={styles.form}>
				<Field label={m.adm_product_name()} error={error?.field("name")}>
					{(id, invalid) => (
						<input
							id={id}
							required
							maxLength={80}
							className={inputClass(invalid)}
							value={values.name}
							onChange={(e) => set("name", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_product_kind()} hint={m.adm_product_kind_hint()}>
					{(id) => (
						<select
							id={id}
							className={selectClass(false)}
							disabled={product !== null}
							value={values.kind}
							onChange={(e) =>
								set("kind", e.target.value as Schemas["ProductKind"])
							}
						>
							<option value="stock">{m.adm_product_stock_kind()}</option>
							<option value="batch">{m.adm_product_batch_kind()}</option>
						</select>
					)}
				</Field>
				<Field
					label={m.adm_product_weight()}
					hint={m.adm_product_weight_hint()}
					error={error?.field("weightGrams")}
				>
					{(id, invalid) => (
						<input
							id={id}
							type="number"
							required
							min={1}
							max={5000}
							className={inputClass(invalid)}
							value={values.weightGrams}
							onChange={(e) => set("weightGrams", e.target.value)}
						/>
					)}
				</Field>
				<Field
					label={m.adm_product_discount()}
					error={error?.field("memberDiscountPercent")}
				>
					{(id, invalid) => (
						<input
							id={id}
							type="number"
							min={0}
							max={90}
							className={inputClass(invalid)}
							value={values.memberDiscountPercent}
							onChange={(e) => set("memberDiscountPercent", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_order()}>
					{(id) => (
						<input
							id={id}
							type="number"
							className={inputClass(false)}
							value={values.sortOrder}
							onChange={(e) => set("sortOrder", e.target.value)}
						/>
					)}
				</Field>
				<Field
					label={m.adm_product_description()}
					full
					error={error?.field("description")}
				>
					{(id, invalid) => (
						<textarea
							id={id}
							maxLength={500}
							className={textareaClass(invalid)}
							value={values.description}
							onChange={(e) => set("description", e.target.value)}
						/>
					)}
				</Field>
			</div>
			<EnglishFields
				filled={Boolean(
					product?.nameEn ||
						product?.descriptionEn ||
						product?.variants.some((v) => v.labelEn),
				)}
			>
				<Field label={m.adm_product_name()}>
					{(id) => (
						<input
							id={id}
							maxLength={80}
							className={inputClass(false)}
							value={values.nameEn}
							onChange={(e) => set("nameEn", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_product_description()} full>
					{(id) => (
						<textarea
							id={id}
							maxLength={500}
							className={textareaClass(false)}
							value={values.descriptionEn}
							onChange={(e) => set("descriptionEn", e.target.value)}
						/>
					)}
				</Field>
				{variants.map((v) => (
					<Field
						key={v.key}
						label={m.adm_variant_en({ label: v.label || "…" })}
					>
						{(id) => (
							<input
								id={id}
								maxLength={40}
								className={inputClass(false)}
								value={v.labelEn}
								onChange={(e) => setVariant(v.key, { labelEn: e.target.value })}
							/>
						)}
					</Field>
				))}
			</EnglishFields>

			<h3 className={styles.cardTitle}>{m.adm_variants()}</h3>
			<p className={styles.hint}>{m.adm_variants_hint()}</p>
			{variants.map((v, index) => (
				<div key={v.key} className={styles.form}>
					<Field
						label={m.adm_variant_label()}
						error={error?.field(`variants[${index}].label`)}
					>
						{(id, invalid) => (
							<input
								id={id}
								required
								maxLength={40}
								className={inputClass(invalid)}
								value={v.label}
								onChange={(e) => setVariant(v.key, { label: e.target.value })}
							/>
						)}
					</Field>
					<Field
						label={m.adm_variant_price()}
						error={error?.field(`variants[${index}].priceCents`)}
					>
						{(id, invalid) => (
							<input
								id={id}
								required
								inputMode="decimal"
								pattern="\d+([.,]\d{1,2})?"
								className={inputClass(invalid)}
								value={v.price}
								onChange={(e) => setVariant(v.key, { price: e.target.value })}
							/>
						)}
					</Field>
					{values.kind === "stock" && (
						<Field
							label={m.adm_variant_stock()}
							error={error?.field(`variants[${index}].stock`)}
						>
							{(id, invalid) => (
								<input
									id={id}
									type="number"
									min={0}
									className={inputClass(invalid)}
									value={v.stock}
									onChange={(e) => setVariant(v.key, { stock: e.target.value })}
								/>
							)}
						</Field>
					)}
					<div className={styles.actions}>
						{v.id ? (
							<label className={styles.checkbox}>
								<input
									type="checkbox"
									checked={v.isActive}
									onChange={(e) =>
										setVariant(v.key, { isActive: e.target.checked })
									}
								/>
								{m.adm_variant_on_sale()}
							</label>
						) : (
							variants.length > 1 && (
								<AdminButton
									variant="ghost"
									onClick={() =>
										setVariants((all) => all.filter((x) => x.key !== v.key))
									}
								>
									{m.adm_remove()}
								</AdminButton>
							)
						)}
					</div>
				</div>
			))}
			<div className={styles.actions}>
				<AdminButton
					onClick={() => setVariants((all) => [...all, newVariant()])}
				>
					{m.adm_add_variant()}
				</AdminButton>
			</div>

			<PhotoPicker
				value={values.photoId}
				onChange={(photoId) => set("photoId", photoId)}
			/>
			{error?.field("photoId") && (
				<Notice tone="error">{error.field("photoId")}</Notice>
			)}
			<div className={styles.actions}>
				<label className={styles.checkbox}>
					<input
						type="checkbox"
						checked={values.isActive}
						onChange={(e) => set("isActive", e.target.checked)}
					/>
					{m.adm_product_active()}
				</label>
				<AdminButton
					type="submit"
					variant="primary"
					busy={save.isPending}
					busyLabel={m.adm_saving()}
				>
					{product ? m.adm_save() : m.adm_add()}
				</AdminButton>
			</div>
		</form>
	);
}
