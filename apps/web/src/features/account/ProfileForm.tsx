import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { PhoneInput } from "#/components/ui/PhoneInput";
import { meQueryKey } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { joinPhone, splitPhone } from "#/lib/phone";
import { accountKey } from "./useAccount";

export function ProfileForm({
	account,
}: {
	account: Schemas["GetAccountResponse"];
}) {
	const queryClient = useQueryClient();
	const landing = useQuery({
		queryKey: ["landing"],
		queryFn: () => unwrap(api.GET("/api/public/landing")),
	});
	const member = account.memberNumber !== null;
	const [values, setValues] = useState({
		displayName: account.displayName,
		fullName: account.fullName ?? "",
		phone: joinPhone(splitPhone(account.phone ?? "")),
		cityCode: account.cityCode ?? "",
		newsletter: account.newsletter,
		photoTagOptIn: account.photoTagOptIn ?? false,
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/conta", {
					body: {
						...values,
						cityCode: values.cityCode || null,
						photoTagOptIn: member ? values.photoTagOptIn : null,
						version: account.version,
					},
				}),
			),
		onSuccess: () =>
			Promise.all(
				[accountKey, meQueryKey, ["socio"]].map((queryKey) =>
					queryClient.invalidateQueries({ queryKey }),
				),
			),
		meta: { success: "Perfil salvo.", inlineError: true },
	});
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		if (
			account.photoTagOptIn &&
			!values.photoTagOptIn &&
			!confirm("Desligar a marcação remove você de todas as fotos. Continuar?")
		)
			return;
		save.mutate();
	};

	return (
		<form className={admin.card} onSubmit={submit}>
			<h2 className={admin.cardTitle}>Seus dados</h2>
			{!account.phone && (
				<Notice>Falta o seu telefone. Completa pra gente?</Notice>
			)}
			{error && !error.problem.errors && (
				<Notice tone="error">{error.summary}</Notice>
			)}
			<p className={admin.muted} style={{ margin: 0 }}>
				E-mail de acesso: <strong>{account.email}</strong>
			</p>
			<Field label="Como te chamamos" error={error?.field("displayName")}>
				{(id, invalid) => (
					<input
						id={id}
						required
						maxLength={80}
						autoComplete="nickname"
						className={inputClass(invalid)}
						value={values.displayName}
						onChange={(e) => set("displayName", e.target.value)}
					/>
				)}
			</Field>
			<Field
				label="Nome completo"
				error={error?.field("fullName")}
				hint={member ? "É o nome que aparece na carteirinha." : undefined}
			>
				{(id, invalid) => (
					<input
						id={id}
						required
						maxLength={120}
						autoComplete="name"
						className={inputClass(invalid)}
						value={values.fullName}
						onChange={(e) => set("fullName", e.target.value)}
					/>
				)}
			</Field>
			<Field label="Telefone (WhatsApp)" error={error?.field("phone")}>
				{(id, invalid) => (
					<PhoneInput
						id={id}
						required
						invalid={invalid}
						inputClassName={inputClass(invalid)}
						selectClassName={selectClass(false)}
						value={values.phone}
						onChange={(phone) => set("phone", phone)}
					/>
				)}
			</Field>
			<Field label="Cidade (opcional)" error={error?.field("cityCode")}>
				{(id, invalid) => (
					<select
						id={id}
						className={selectClass(invalid)}
						value={values.cityCode}
						onChange={(e) => set("cityCode", e.target.value)}
					>
						<option value="">Prefiro não dizer</option>
						{landing.data?.cities.map((city) => (
							<option key={city.code} value={city.code.trim()}>
								{city.name}
							</option>
						))}
					</select>
				)}
			</Field>
			<label className={admin.checkbox}>
				<input
					type="checkbox"
					checked={values.newsletter}
					onChange={(e) => set("newsletter", e.target.checked)}
				/>
				Quero receber novidades da torcida por e-mail
			</label>
			{member && (
				<label className={admin.checkbox}>
					<input
						type="checkbox"
						checked={values.photoTagOptIn}
						onChange={(e) => set("photoTagOptIn", e.target.checked)}
					/>
					Pode me marcar nas fotos da torcida
				</label>
			)}
			<span className={admin.hint}>
				Como cuidamos dos seus dados: <Link to="/privacidade">privacidade</Link>
				.
			</span>
			<AdminButton
				type="submit"
				variant="primary"
				busy={save.isPending}
				busyLabel="Salvando…"
			>
				Salvar perfil
			</AdminButton>
		</form>
	);
}
