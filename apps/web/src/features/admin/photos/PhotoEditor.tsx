import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import {
	CONSENT_BASIS,
	formatDateTime,
	PHOTO_VISIBILITY,
} from "#/features/admin/ui/labels";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, photoUrl, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";
import { PhotoTags } from "./PhotoTags";

type Photo = Schemas["GetPhotoResponse"];

/** Painel de edição de uma foto: descrição, consentimento (GDPR) e onde ela aparece. */
export function PhotoEditor({
	id,
	onClose,
}: {
	id: string;
	onClose: () => void;
}) {
	const photo = useQuery({
		queryKey: ["photos", "detail", id],
		queryFn: () =>
			unwrap(api.GET("/api/admin/photos/{id}", { params: { path: { id } } })),
	});

	if (photo.isPending) return <PageLoader />;
	if (photo.isError)
		return <LoadError query={photo}>{m.adm_photo_missing()}</LoadError>;
	return (
		<PhotoEditorForm
			key={photo.data.version}
			photo={photo.data}
			onClose={onClose}
		/>
	);
}

function PhotoEditorForm({
	photo,
	onClose,
}: {
	photo: Photo;
	onClose: () => void;
}) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({
		altText: photo.altText ?? "",
		title: photo.title ?? "",
		caption: photo.caption ?? "",
		takenOn: photo.takenOn ?? "",
		visibility: photo.visibility,
		consentBasis: photo.consentBasis,
		consentNote: photo.consentNote ?? "",
		wallFeatured: photo.wallFeatured,
		wallSortOrder: photo.wallSortOrder?.toString() ?? "",
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((current) => ({ ...current, [key]: value }));
	const nullable = (value: string) =>
		value.trim() === "" ? null : value.trim();
	const path = { params: { path: { id: photo.id } } };

	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/photos/{id}", {
					...path,
					body: {
						altText: nullable(values.altText),
						title: nullable(values.title),
						caption: nullable(values.caption),
						takenOn: nullable(values.takenOn),
						eventId: null,
						visibility: values.visibility,
						consentBasis: values.consentBasis,
						consentNote: nullable(values.consentNote),
						wallFeatured: values.wallFeatured,
						wallSortOrder:
							values.wallSortOrder === "" ? null : Number(values.wallSortOrder),
						version: photo.version,
					},
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["photos"] }),
		meta: { success: m.adm_photo_saved() },
	});
	const remove = useMutation({
		mutationFn: () => unwrap(api.DELETE("/api/admin/photos/{id}", path)),
		onSuccess: async () => {
			await queryClient.invalidateQueries({ queryKey: ["photos"] });
			onClose();
		},
		meta: { success: m.adm_photo_deleted() },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.card} onSubmit={submit}>
			<div className={styles.pageHeader}>
				<h2 className={styles.cardTitle}>{m.adm_edit_photo()}</h2>
				<AdminButton variant="ghost" onClick={onClose}>
					{m.adm_close()}
				</AdminButton>
			</div>
			<img
				src={photoUrl(photo.baseUrl, 1024)}
				alt={photo.altText ?? ""}
				style={{
					aspectRatio: `${photo.width} / ${photo.height}`,
					objectFit: "contain",
				}}
				className={styles.thumb}
			/>
			{error && <Notice tone="error">{error.summary}</Notice>}

			<Field
				label={m.adm_alt()}
				error={error?.field("altText")}
				hint={m.adm_alt_hint()}
			>
				{(fieldId, invalid) => (
					<input
						id={fieldId}
						maxLength={300}
						className={inputClass(invalid)}
						value={values.altText}
						onChange={(e) => set("altText", e.target.value)}
					/>
				)}
			</Field>
			<Field label={m.adm_title()} hint={m.adm_wall_title_hint()}>
				{(fieldId) => (
					<input
						id={fieldId}
						maxLength={120}
						className={inputClass(false)}
						value={values.title}
						onChange={(e) => set("title", e.target.value)}
					/>
				)}
			</Field>
			<Field label={m.adm_caption()}>
				{(fieldId) => (
					<input
						id={fieldId}
						maxLength={300}
						className={inputClass(false)}
						value={values.caption}
						onChange={(e) => set("caption", e.target.value)}
					/>
				)}
			</Field>
			<Field label={m.adm_photo_date()}>
				{(fieldId) => (
					<input
						id={fieldId}
						type="date"
						className={inputClass(false)}
						value={values.takenOn}
						onChange={(e) => set("takenOn", e.target.value)}
					/>
				)}
			</Field>

			<Field
				label={m.adm_consent()}
				error={error?.field("consentBasis")}
				hint={
					photo.consentConfirmedAt
						? m.adm_consent_at({
								date: formatDateTime(photo.consentConfirmedAt),
							})
						: m.adm_consent_question()
				}
			>
				{(fieldId, invalid) => (
					<select
						id={fieldId}
						className={selectClass(invalid)}
						value={values.consentBasis}
						onChange={(e) => {
							const consentBasis = e.target.value as Schemas["ConsentBasis"];
							// Consentimento retirado: a foto sai do site na hora.
							setValues((v) =>
								consentBasis === "withdrawn"
									? {
											...v,
											consentBasis,
											visibility: "private",
											wallFeatured: false,
										}
									: { ...v, consentBasis },
							);
						}}
					>
						{Object.entries(CONSENT_BASIS).map(([value, label]) => (
							<option key={value} value={value}>
								{label}
							</option>
						))}
					</select>
				)}
			</Field>
			<Field label={m.adm_consent_note()} hint={m.adm_consent_note_hint()}>
				{(fieldId) => (
					<input
						id={fieldId}
						maxLength={500}
						className={inputClass(false)}
						value={values.consentNote}
						onChange={(e) => set("consentNote", e.target.value)}
					/>
				)}
			</Field>
			<Field label={m.adm_who_sees()} error={error?.field("visibility")}>
				{(fieldId, invalid) => (
					<select
						id={fieldId}
						className={selectClass(invalid)}
						value={values.visibility}
						onChange={(e) =>
							set("visibility", e.target.value as Schemas["PhotoVisibility"])
						}
					>
						{Object.entries(PHOTO_VISIBILITY).map(([value, label]) => (
							<option key={value} value={value}>
								{label}
							</option>
						))}
					</select>
				)}
			</Field>
			<label className={styles.checkbox}>
				<input
					type="checkbox"
					checked={values.wallFeatured}
					disabled={values.visibility !== "public"}
					onChange={(e) => set("wallFeatured", e.target.checked)}
				/>
				{m.adm_show_on_wall()}
			</label>
			{error?.field("wallFeatured") && (
				<span className={styles.error}>{error.field("wallFeatured")}</span>
			)}
			{values.wallFeatured && (
				<Field label={m.adm_wall_position()} hint={m.adm_wall_position_hint()}>
					{(fieldId) => (
						<input
							id={fieldId}
							type="number"
							min={1}
							className={inputClass(false)}
							value={values.wallSortOrder}
							onChange={(e) => set("wallSortOrder", e.target.value)}
						/>
					)}
				</Field>
			)}

			<PhotoTags photoId={photo.id} />

			<div className={styles.actions}>
				<AdminButton
					type="submit"
					variant="primary"
					busy={save.isPending}
					busyLabel={m.adm_saving()}
				>
					{m.adm_save_photo()}
				</AdminButton>
				<AdminButton
					variant="danger"
					busy={remove.isPending}
					busyLabel={m.adm_deleting()}
					onClick={() =>
						confirm(m.adm_confirm_delete_photo()) && remove.mutate()
					}
				>
					{m.adm_delete()}
				</AdminButton>
			</div>
		</form>
	);
}
