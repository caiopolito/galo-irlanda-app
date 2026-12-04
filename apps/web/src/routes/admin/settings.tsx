import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { EnglishFields } from "#/features/admin/ui/EnglishFields";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { PhotoPicker } from "#/features/admin/ui/PhotoPicker";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/settings")({
	component: Settings,
});

function Settings() {
	const settings = useQuery({
		queryKey: ["settings"],
		queryFn: () => unwrap(api.GET("/api/admin/settings")),
	});

	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_settings()} subtitle={m.adm_settings_sub()} />
			{settings.isPending && <PageLoader />}
			{settings.isError && <LoadError query={settings} />}
			{settings.data && (
				<SettingsForm key={settings.data.version} settings={settings.data} />
			)}
		</div>
	);
}

function SettingsForm({
	settings,
}: {
	settings: Schemas["GetSiteSettingsResponse"];
}) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({
		heroPhotoId: settings.heroPhotoId,
		fee:
			settings.membershipFeeCents === null
				? ""
				: (settings.membershipFeeCents / 100).toFixed(2),
		whatsappUrl: settings.whatsappUrl ?? "",
		instagramUrl: settings.instagramUrl ?? "",
		contactEmail: settings.contactEmail ?? "",
		kitContents: settings.kitContents ?? "",
		kitContentsEn: settings.kitContentsEn ?? "",
		kitDeliveryInfo: settings.kitDeliveryInfo ?? "",
		kitDeliveryInfoEn: settings.kitDeliveryInfoEn ?? "",
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const nullable = (value: string) =>
		value.trim() === "" ? null : value.trim();

	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/settings", {
					body: {
						heroPhotoId: values.heroPhotoId,
						membershipFeeCents:
							values.fee === ""
								? null
								: Math.round(Number(values.fee.replace(",", ".")) * 100),
						whatsappUrl: nullable(values.whatsappUrl),
						instagramUrl: nullable(values.instagramUrl),
						contactEmail: nullable(values.contactEmail),
						kitContents: nullable(values.kitContents),
						kitContentsEn: nullable(values.kitContentsEn),
						kitDeliveryInfo: nullable(values.kitDeliveryInfo),
						kitDeliveryInfoEn: nullable(values.kitDeliveryInfoEn),
						version: settings.version,
					},
				}),
			),
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ["settings"] }),
		meta: { success: m.adm_settings_saved() },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		save.mutate();
	};

	return (
		<form className={styles.page} onSubmit={submit}>
			{error && <Notice tone="error">{error.summary}</Notice>}
			<section className={styles.card}>
				<div className={styles.form}>
					<Field
						label={m.adm_home_photo()}
						full
						error={error?.field("heroPhotoId")}
						hint={m.adm_home_photo_hint()}
					>
						{() => (
							<PhotoPicker
								value={values.heroPhotoId}
								onChange={(id) => set("heroPhotoId", id)}
							/>
						)}
					</Field>
					<Field
						label={m.adm_fee_euro()}
						error={error?.field("membershipFeeCents")}
						hint={m.adm_fee_hint()}
					>
						{(id, invalid) => (
							<input
								id={id}
								inputMode="decimal"
								className={inputClass(invalid)}
								value={values.fee}
								onChange={(e) => set("fee", e.target.value)}
							/>
						)}
					</Field>
					<Field
						label={m.adm_kit_contents()}
						full
						error={error?.field("kitContents")}
						hint={m.adm_kit_contents_hint()}
					>
						{(id, invalid) => (
							<input
								id={id}
								maxLength={200}
								className={inputClass(invalid)}
								value={values.kitContents}
								onChange={(e) => set("kitContents", e.target.value)}
							/>
						)}
					</Field>
					<Field
						label={m.adm_kit_delivery()}
						full
						error={error?.field("kitDeliveryInfo")}
						hint={m.adm_kit_delivery_hint()}
					>
						{(id, invalid) => (
							<input
								id={id}
								maxLength={200}
								className={inputClass(invalid)}
								value={values.kitDeliveryInfo}
								onChange={(e) => set("kitDeliveryInfo", e.target.value)}
							/>
						)}
					</Field>
					<Field
						label={m.adm_contact_email()}
						error={error?.field("contactEmail")}
					>
						{(id, invalid) => (
							<input
								id={id}
								type="email"
								className={inputClass(invalid)}
								value={values.contactEmail}
								onChange={(e) => set("contactEmail", e.target.value)}
							/>
						)}
					</Field>
					<Field
						label={m.adm_whatsapp_group()}
						error={error?.field("whatsappUrl")}
						hint={m.adm_whatsapp_hint()}
					>
						{(id, invalid) => (
							<input
								id={id}
								type="url"
								className={inputClass(invalid)}
								value={values.whatsappUrl}
								onChange={(e) => set("whatsappUrl", e.target.value)}
							/>
						)}
					</Field>
					<Field label="Instagram" error={error?.field("instagramUrl")}>
						{(id, invalid) => (
							<input
								id={id}
								type="url"
								className={inputClass(invalid)}
								value={values.instagramUrl}
								onChange={(e) => set("instagramUrl", e.target.value)}
							/>
						)}
					</Field>
				</div>
				<EnglishFields
					filled={Boolean(settings.kitContentsEn || settings.kitDeliveryInfoEn)}
				>
					<Field label={m.adm_kit_contents()} full>
						{(id) => (
							<input
								id={id}
								maxLength={200}
								className={inputClass(false)}
								value={values.kitContentsEn}
								onChange={(e) => set("kitContentsEn", e.target.value)}
							/>
						)}
					</Field>
					<Field label={m.adm_kit_delivery()} full>
						{(id) => (
							<input
								id={id}
								maxLength={200}
								className={inputClass(false)}
								value={values.kitDeliveryInfoEn}
								onChange={(e) => set("kitDeliveryInfoEn", e.target.value)}
							/>
						)}
					</Field>
				</EnglishFields>
			</section>
			<div className={styles.actions}>
				<AdminButton
					type="submit"
					variant="primary"
					busy={save.isPending}
					busyLabel={m.adm_saving()}
				>
					{m.adm_save_settings()}
				</AdminButton>
			</div>
		</form>
	);
}
