import { useMutation, useQuery } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { PhoneInput } from "#/components/ui/PhoneInput";
import { Turnstile } from "#/components/ui/Turnstile";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { ApiError, api, unwrap } from "#/lib/api";
import { afterSignIn, safeReturnPath } from "#/lib/return-path";

export const Route = createFileRoute("/criar-conta/")({
	ssr: false,
	validateSearch: (search: Record<string, unknown>): { voltar?: string } => ({
		voltar: safeReturnPath(search.voltar),
	}),
	head: () => ({
		meta: [
			{ title: "Criar conta · Galo Irlanda" },
			{
				name: "description",
				content: "Crie sua conta grátis na torcida de atleticanos na Irlanda.",
			},
		],
	}),
	component: CreateAccount,
});

function CreateAccount() {
	const { voltar } = Route.useSearch();
	const me = useMe();

	if (me.isPending) return <PageLoader />;
	// Já tem sessão: não há o que cadastrar.
	if (me.data) {
		const { roles } = me.data;
		return <RedirectOnce to={() => afterSignIn(voltar, roles)} />;
	}

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<h1 className={styles.title}>Criar conta</h1>
				<p className={styles.lead}>
					É de graça: você ganha um perfil e entra no grupo da torcida no
					WhatsApp. Sem senha, a gente confirma pelo e-mail.
				</p>
				<SignupForm voltar={voltar} />
				<p>
					Já tem conta?{" "}
					<Link to="/entrar" search={{ voltar }}>
						Entrar
					</Link>
					. Quer carteirinha e benefícios?{" "}
					<Link to="/seja-socio">Seja sócio</Link>.
				</p>
			</main>
		</>
	);
}

function SignupForm({ voltar }: { voltar: string | undefined }) {
	const landing = useQuery({
		queryKey: ["landing"],
		queryFn: () => unwrap(api.GET("/api/public/landing")),
	});
	const [values, setValues] = useState({
		fullName: "",
		email: "",
		phone: "",
		cityCode: "DUB",
		newsletter: false,
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const [token, setToken] = useState("");
	const [attempt, setAttempt] = useState(0);
	const signup = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/auth/signup", {
					body: {
						...values,
						cityCode: values.cityCode || null,
						turnstileToken: token,
						returnTo: voltar ?? null,
					},
				}),
			),
		// O token do Turnstile só vale uma vez.
		onError: () => setAttempt((n) => n + 1),
		meta: { inlineError: true },
	});
	const error = signup.error instanceof ApiError ? signup.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		signup.mutate();
	};

	if (signup.isSuccess)
		return (
			<Notice tone="success">
				{signup.data.message} Confira <strong>{values.email}</strong> (e o
				spam).
			</Notice>
		);

	return (
		<form className={admin.card} onSubmit={submit} style={{ width: "100%" }}>
			<Field label="Nome completo" error={error?.field("fullName")}>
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
			<Field label="E-mail" error={error?.field("email")}>
				{(id, invalid) => (
					<input
						id={id}
						type="email"
						required
						autoComplete="email"
						className={inputClass(invalid)}
						value={values.email}
						onChange={(e) => set("email", e.target.value)}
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
			<span className={admin.hint}>
				Como cuidamos dos seus dados: <Link to="/privacidade">privacidade</Link>
				.
			</span>
			<Turnstile key={attempt} onToken={setToken} />
			{error?.field("turnstileToken") && (
				<Notice tone="error">{error.field("turnstileToken")}</Notice>
			)}
			{error && !error.problem.errors && (
				<Notice tone="error">{error.summary}</Notice>
			)}
			<AdminButton
				type="submit"
				variant="primary"
				disabled={!token}
				busy={signup.isPending}
				busyLabel="Enviando…"
			>
				Criar conta
			</AdminButton>
		</form>
	);
}
