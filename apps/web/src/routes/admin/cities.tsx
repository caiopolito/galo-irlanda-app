import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EnglishFields } from "#/features/admin/ui/EnglishFields";
import { Field, inputClass, textareaClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { PhotoPicker } from "#/features/admin/ui/PhotoPicker";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/cities")({ component: Cities });

function Cities() {
	const cities = useQuery({
		queryKey: ["cities"],
		queryFn: () => unwrap(api.GET("/api/admin/cities")),
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_cities()} subtitle={m.adm_cities_sub()} />
			{cities.isPending && <Skeleton />}
			{cities.isError && <LoadError query={cities} />}
			{cities.data?.map((city) => (
				<CityCard key={`${city.code}-${city.version}`} city={city} />
			))}
			<NewCity />
		</div>
	);
}

function CityCard({ city }: { city: Schemas["ListCitiesItem"] }) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({
		name: city.name,
		blurb: city.blurb ?? "",
		blurbEn: city.blurbEn ?? "",
		photoId: city.photoId,
		sortOrder: city.sortOrder.toString(),
		isActive: city.isActive,
	});
	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/cities/{code}", {
					params: { path: { code: city.code.trim() } },
					body: {
						name: values.name,
						blurb: values.blurb || null,
						blurbEn: values.blurbEn || null,
						photoId: values.photoId,
						sortOrder: Number(values.sortOrder || 0),
						isActive: values.isActive,
						version: city.version,
					},
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["cities"] }),
		meta: { success: m.adm_city_saved() },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.card} onSubmit={submit}>
			<h2 className={styles.cardTitle}>
				{city.code.trim()} · {city.name}
			</h2>
			{error && <Notice tone="error">{error.summary}</Notice>}
			<div className={styles.form}>
				<Field label={m.adm_name()} error={error?.field("name")}>
					{(id, invalid) => (
						<input
							id={id}
							required
							className={inputClass(invalid)}
							value={values.name}
							onChange={(e) => setValues({ ...values, name: e.target.value })}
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
							onChange={(e) =>
								setValues({ ...values, sortOrder: e.target.value })
							}
						/>
					)}
				</Field>
				<Field label={m.adm_text()} full>
					{(id) => (
						<textarea
							id={id}
							maxLength={400}
							className={textareaClass(false)}
							style={{ minHeight: 80 }}
							value={values.blurb}
							onChange={(e) => setValues({ ...values, blurb: e.target.value })}
						/>
					)}
				</Field>
				<Field label={m.adm_photo()}>
					{() => (
						<PhotoPicker
							value={values.photoId}
							onChange={(photoId) => setValues({ ...values, photoId })}
						/>
					)}
				</Field>
				<label className={styles.checkbox}>
					<input
						type="checkbox"
						checked={values.isActive}
						onChange={(e) =>
							setValues({ ...values, isActive: e.target.checked })
						}
					/>
					{m.adm_shows_on_site()}
				</label>
			</div>
			<EnglishFields filled={Boolean(city.blurbEn)}>
				<Field label={m.adm_text()} full>
					{(id) => (
						<textarea
							id={id}
							maxLength={400}
							className={textareaClass(false)}
							style={{ minHeight: 80 }}
							value={values.blurbEn}
							onChange={(e) =>
								setValues({ ...values, blurbEn: e.target.value })
							}
						/>
					)}
				</Field>
			</EnglishFields>
			<div className={styles.actions}>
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

function NewCity() {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({ code: "", name: "" });
	const create = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/admin/cities", {
					body: {
						code: values.code,
						name: values.name,
						blurb: null,
						sortOrder: 99,
					},
				}),
			),
		onSuccess: async () => {
			setValues({ code: "", name: "" });
			await queryClient.invalidateQueries({ queryKey: ["cities"] });
		},
		meta: { success: m.adm_city_added() },
	});
	const error = create.error instanceof ApiError ? create.error : null;

	return (
		<form
			className={styles.card}
			onSubmit={(event) => {
				event.preventDefault();
				create.mutate();
			}}
		>
			<h2 className={styles.cardTitle}>{m.adm_new_city()}</h2>
			{error && <Notice tone="error">{error.summary}</Notice>}
			<div className={styles.form}>
				<Field
					label={m.adm_code()}
					hint={m.adm_code_hint()}
					error={error?.field("code")}
				>
					{(id, invalid) => (
						<input
							id={id}
							required
							maxLength={3}
							className={inputClass(invalid)}
							value={values.code}
							onChange={(e) =>
								setValues({ ...values, code: e.target.value.toUpperCase() })
							}
						/>
					)}
				</Field>
				<Field label={m.adm_name()} error={error?.field("name")}>
					{(id, invalid) => (
						<input
							id={id}
							required
							className={inputClass(invalid)}
							value={values.name}
							onChange={(e) => setValues({ ...values, name: e.target.value })}
						/>
					)}
				</Field>
			</div>
			<div className={styles.actions}>
				<AdminButton
					type="submit"
					busy={create.isPending}
					busyLabel={m.adm_adding()}
				>
					{m.adm_add_city()}
				</AdminButton>
			</div>
		</form>
	);
}
