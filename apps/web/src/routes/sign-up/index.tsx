import { useMutation, useQuery } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { PhoneInput } from "#/components/ui/PhoneInput";
import { Turnstile } from "#/components/ui/Turnstile";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { SocialSignIn } from "#/features/account/SocialSignIn";
import { useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { ApiError, api, unwrap } from "#/lib/api";
import { afterSignIn, safeReturnPath } from "#/lib/return-path";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/sign-up/")({
	ssr: false,
	validateSearch: (search: Record<string, unknown>): { returnTo?: string } => ({
		returnTo: safeReturnPath(search.returnTo),
	}),
	head: () => ({
		meta: [
			{ title: m.signup_title() },
			{
				name: "description",
				content: m.signup_description(),
			},
		],
	}),
	component: CreateAccount,
});

function CreateAccount() {
	const { returnTo } = Route.useSearch();
	const me = useMe();

	if (me.isPending) return <PageLoader />;
	// Já tem sessão: não há o que cadastrar.
	if (me.data) {
		const { roles } = me.data;
		return <RedirectOnce to={() => afterSignIn(returnTo, roles)} />;
	}

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<h1 className={styles.title}>{m.create_account()}</h1>
				<p className={styles.lead}>{m.signup_lead()}</p>
				<SocialSignIn returnTo={returnTo}>
					<SignupForm returnTo={returnTo} />
				</SocialSignIn>
				<p>
					{m.have_account()}{" "}
					<Link to="/sign-in" search={{ returnTo }}>
						{m.sign_in()}
					</Link>
					. {m.want_card()} <Link to="/join">{m.become_member()}</Link>.
				</p>
			</main>
		</>
	);
}

function SignupForm({ returnTo }: { returnTo: string | undefined }) {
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
						returnTo: returnTo ?? null,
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
				{m.signup_sent()} {m.check_inbox()} <strong>{values.email}</strong>.
			</Notice>
		);

	return (
		<form className={admin.card} onSubmit={submit} style={{ width: "100%" }}>
			<Field label={m.full_name()} error={error?.field("fullName")}>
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
			<Field label={m.email()} error={error?.field("email")}>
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
			<Field label={m.phone_label()} error={error?.field("phone")}>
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
			<Field label={m.city_optional()} error={error?.field("cityCode")}>
				{(id, invalid) => (
					<select
						id={id}
						className={selectClass(invalid)}
						value={values.cityCode}
						onChange={(e) => set("cityCode", e.target.value)}
					>
						<option value="">{m.prefer_not()}</option>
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
				{m.newsletter_optin()}
			</label>
			<span className={admin.hint}>
				{m.data_care()} <Link to="/privacy">{m.privacy_link()}</Link>.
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
				busyLabel={m.sending()}
			>
				{m.create_account()}
			</AdminButton>
		</form>
	);
}
