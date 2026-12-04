import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EnglishFields } from "#/features/admin/ui/EnglishFields";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/benefits")({
	component: Benefits,
});

function Benefits() {
	const benefits = useQuery({
		queryKey: ["benefits"],
		queryFn: () => unwrap(api.GET("/api/admin/benefits")),
	});
	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_benefits()} subtitle={m.adm_benefits_sub()} />
			{benefits.isPending && <Skeleton />}
			{benefits.isError && <LoadError query={benefits} />}
			{benefits.data?.map((benefit) => (
				<BenefitRow
					key={`${benefit.id}-${benefit.version}`}
					benefit={benefit}
				/>
			))}
			<BenefitRow benefit={null} />
		</div>
	);
}

function BenefitRow({
	benefit,
}: {
	benefit: Schemas["ListBenefitsItem"] | null;
}) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({
		headline: benefit?.headline ?? "",
		title: benefit?.title ?? "",
		description: benefit?.description ?? "",
		highlight: benefit?.highlight ?? false,
		sortOrder: benefit?.sortOrder.toString() ?? "0",
		isActive: benefit?.isActive ?? true,
		headlineEn: benefit?.headlineEn ?? "",
		titleEn: benefit?.titleEn ?? "",
		descriptionEn: benefit?.descriptionEn ?? "",
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const refresh = () =>
		queryClient.invalidateQueries({ queryKey: ["benefits"] });
	const body = () => ({
		headline: values.headline,
		title: values.title,
		description: values.description || null,
		venueId: null,
		highlight: values.highlight,
		sortOrder: Number(values.sortOrder || 0),
		isActive: values.isActive,
		headlineEn: values.headlineEn || null,
		titleEn: values.titleEn || null,
		descriptionEn: values.descriptionEn || null,
	});

	const save = useMutation({
		mutationFn: () =>
			benefit
				? unwrap(
						api.PUT("/api/admin/benefits/{id}", {
							params: { path: { id: benefit.id } },
							body: { ...body(), version: benefit.version },
						}),
					)
				: unwrap(
						api.POST("/api/admin/benefits", {
							body: { ...body(), version: null },
						}),
					),
		onSuccess: async () => {
			if (!benefit)
				setValues({
					headline: "",
					title: "",
					description: "",
					highlight: false,
					sortOrder: "0",
					isActive: true,
					headlineEn: "",
					titleEn: "",
					descriptionEn: "",
				});
			await refresh();
		},
		meta: { success: m.adm_benefit_saved() },
	});
	const remove = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/benefits/{id}", {
					params: { path: { id: benefit?.id ?? "" } },
				}),
			),
		onSuccess: refresh,
		meta: { success: m.adm_benefit_deleted() },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.card} onSubmit={submit}>
			{!benefit && <h2 className={styles.cardTitle}>{m.adm_new_benefit()}</h2>}
			{error && <Notice tone="error">{error.summary}</Notice>}
			<div className={styles.form}>
				<Field
					label={m.adm_headline()}
					hint={m.adm_headline_hint()}
					error={error?.field("headline")}
				>
					{(id, invalid) => (
						<input
							id={id}
							required
							maxLength={20}
							className={inputClass(invalid)}
							value={values.headline}
							onChange={(e) => set("headline", e.target.value)}
						/>
					)}
				</Field>
				<Field
					label={m.adm_title()}
					hint={m.adm_benefit_title_hint()}
					error={error?.field("title")}
				>
					{(id, invalid) => (
						<input
							id={id}
							required
							maxLength={80}
							className={inputClass(invalid)}
							value={values.title}
							onChange={(e) => set("title", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_detail()}>
					{(id) => (
						<input
							id={id}
							maxLength={200}
							className={inputClass(false)}
							value={values.description}
							onChange={(e) => set("description", e.target.value)}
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
			</div>
			<EnglishFields
				filled={Boolean(
					benefit?.headlineEn || benefit?.titleEn || benefit?.descriptionEn,
				)}
			>
				<Field label={m.adm_headline()}>
					{(id) => (
						<input
							id={id}
							maxLength={20}
							className={inputClass(false)}
							value={values.headlineEn}
							onChange={(e) => set("headlineEn", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_title()}>
					{(id) => (
						<input
							id={id}
							maxLength={80}
							className={inputClass(false)}
							value={values.titleEn}
							onChange={(e) => set("titleEn", e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_detail()}>
					{(id) => (
						<input
							id={id}
							maxLength={200}
							className={inputClass(false)}
							value={values.descriptionEn}
							onChange={(e) => set("descriptionEn", e.target.value)}
						/>
					)}
				</Field>
			</EnglishFields>
			<div className={styles.actions}>
				<label className={styles.checkbox}>
					<input
						type="checkbox"
						checked={values.highlight}
						onChange={(e) => set("highlight", e.target.checked)}
					/>
					{m.adm_amber()}
				</label>
				<label className={styles.checkbox}>
					<input
						type="checkbox"
						checked={values.isActive}
						onChange={(e) => set("isActive", e.target.checked)}
					/>
					{m.adm_active()}
				</label>
				<AdminButton
					type="submit"
					variant={benefit ? "secondary" : "primary"}
					busy={save.isPending}
					busyLabel={m.adm_saving()}
				>
					{benefit ? m.adm_save() : m.adm_add()}
				</AdminButton>
				{benefit && (
					<AdminButton
						variant="danger"
						busy={remove.isPending}
						busyLabel={m.adm_deleting()}
						onClick={() =>
							confirm(m.adm_confirm_delete_benefit()) && remove.mutate()
						}
					>
						{m.adm_delete()}
					</AdminButton>
				)}
			</div>
		</form>
	);
}
