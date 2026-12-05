import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createFileRoute, Link, useRouter } from "@tanstack/react-router";
import { type FormEvent, useEffect, useRef, useState } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { Logo } from "#/components/ui/Logo";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { SocialSignIn } from "#/features/account/SocialSignIn";
import { meQueryKey, useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { localePath } from "#/lib/locale";
import { afterSignIn, safeReturnPath } from "#/lib/return-path";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/sign-in")({
	ssr: false,
	validateSearch: (
		search: Record<string, unknown>,
	): { token?: string; returnTo?: string; error?: string } => ({
		token: typeof search.token === "string" ? search.token : undefined,
		returnTo: safeReturnPath(search.returnTo),
		// Volta do Google/Apple que não deu certo (ADR 0039).
		error: typeof search.error === "string" ? search.error : undefined,
	}),
	head: () => ({
		meta: [{ title: m.signin_title() }, { name: "robots", content: "noindex" }],
	}),
	component: Login,
});

function Login() {
	const { token, returnTo, error } = Route.useSearch();
	const me = useMe();
	// Já logado e sem link para consumir: segue para onde ia.
	const [arrived] = useState(() => !token);
	if (arrived && me.data) {
		const { roles } = me.data;
		return <RedirectOnce to={() => afterSignIn(returnTo, roles)} />;
	}

	return (
		<main
			style={{ maxWidth: 440, margin: "0 auto", padding: "64px var(--gutter)" }}
		>
			<div className={styles.page}>
				<div className={styles.actions}>
					<Logo size={56} />
					<h1 className={styles.pageTitle}>{m.sign_in()}</h1>
				</div>
				{token ? (
					<ConsumeToken token={token} returnTo={returnTo} />
				) : (
					<>
						{error && <Notice tone="error">{externalError(error)}</Notice>}
						<SocialSignIn returnTo={returnTo} startOpen={Boolean(error)}>
							<RequestLink returnTo={returnTo} />
						</SocialSignIn>
						<p className={styles.muted}>
							{m.no_account()}{" "}
							<Link to="/sign-up" search={{ returnTo }}>
								{m.create_free()}
							</Link>
						</p>
					</>
				)}
			</div>
		</main>
	);
}

function externalError(code: string) {
	if (code === "link") return m.signin_external_link();
	if (code === "email") return m.signin_external_email();
	if (code === "account") return m.signin_external_account();
	return m.signin_external_failed();
}

function RequestLink({ returnTo }: { returnTo: string | undefined }) {
	const [email, setEmail] = useState("");
	const request = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/auth/magic-link", {
					body: { email, returnTo: returnTo ?? null },
				}),
			),
		meta: { inlineError: true },
	});
	const error = request.error instanceof ApiError ? request.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		request.mutate();
	};

	if (request.isSuccess) {
		return (
			<Notice tone="success">
				{m.signin_sent()} {m.check_inbox()} <strong>{email}</strong>.{" "}
				{m.signin_missing()}
			</Notice>
		);
	}

	return (
		<form className={styles.card} onSubmit={submit}>
			<p className={styles.muted} style={{ margin: 0 }}>
				{m.signin_lead()}
			</p>
			<Field label={m.email()} error={error?.field("email")}>
				{(id, invalid) => (
					<input
						id={id}
						type="email"
						required
						autoComplete="email"
						className={inputClass(invalid)}
						value={email}
						onChange={(e) => setEmail(e.target.value)}
					/>
				)}
			</Field>
			{error && !error.field("email") && (
				<Notice tone="error">{error.summary}</Notice>
			)}
			<AdminButton
				type="submit"
				variant="primary"
				busy={request.isPending}
				busyLabel={m.sending_link()}
			>
				{m.send_link()}
			</AdminButton>
		</form>
	);
}

function ConsumeToken({
	token,
	returnTo,
}: {
	token: string;
	returnTo: string | undefined;
}) {
	const router = useRouter();
	const queryClient = useQueryClient();
	const consume = useMutation({
		mutationFn: () =>
			unwrap(api.POST("/api/auth/magic-link/consume", { body: { token } })),
		meta: { inlineError: true },
		onSuccess: async (user) => {
			await queryClient.invalidateQueries({ queryKey: meQueryKey });
			router.history.replace(localePath(afterSignIn(returnTo, user.roles)));
		},
	});

	// O link só vale uma vez: consome uma única vez, mesmo com o StrictMode montando duas vezes.
	const started = useRef(false);
	useEffect(() => {
		if (started.current) return;
		started.current = true;
		consume.mutate();
	}, [consume]);

	if (consume.isError) {
		const error = consume.error instanceof ApiError ? consume.error : null;
		return (
			<div className={styles.page}>
				<Notice tone="error">
					{error?.field("token") ?? error?.summary ?? m.signin_failed()}
				</Notice>
				<a href={localePath("/sign-in")} className={styles.rowLink}>
					{m.new_link()}
				</a>
			</div>
		);
	}

	return <PageLoader />;
}
