import { useMutation, useQueryClient } from "@tanstack/react-query";
import { createFileRoute, Link, useRouter } from "@tanstack/react-router";
import { type FormEvent, useEffect, useRef, useState } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { Logo } from "#/components/ui/Logo";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { meQueryKey, useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { afterSignIn, safeReturnPath } from "#/lib/return-path";

export const Route = createFileRoute("/sign-in")({
	ssr: false,
	validateSearch: (
		search: Record<string, unknown>,
	): { token?: string; returnTo?: string } => ({
		token: typeof search.token === "string" ? search.token : undefined,
		returnTo: safeReturnPath(search.returnTo),
	}),
	head: () => ({
		meta: [
			{ title: "Entrar · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Login,
});

function Login() {
	const { token, returnTo } = Route.useSearch();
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
					<h1 className={styles.pageTitle}>Entrar</h1>
				</div>
				{token ? (
					<ConsumeToken token={token} returnTo={returnTo} />
				) : (
					<>
						<RequestLink returnTo={returnTo} />
						<p className={styles.muted}>
							Ainda não tem conta?{" "}
							<Link to="/sign-up" search={{ returnTo }}>
								Criar conta grátis
							</Link>
						</p>
					</>
				)}
			</div>
		</main>
	);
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
				{request.data.message} Confira a caixa de entrada (e o spam) de{" "}
				<strong>{email}</strong>.
			</Notice>
		);
	}

	return (
		<form className={styles.card} onSubmit={submit}>
			<p className={styles.muted} style={{ margin: 0 }}>
				Mandamos um link de acesso para o seu e-mail. Sem senha.
			</p>
			<Field label="E-mail" error={error?.field("email")}>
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
				busyLabel="Enviando o link…"
			>
				Enviar link de acesso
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
			router.history.replace(afterSignIn(returnTo, user.roles));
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
					{error?.field("token") ??
						error?.summary ??
						"Não foi possível entrar."}
				</Notice>
				<a href="/sign-in" className={styles.rowLink}>
					Pedir um novo link
				</a>
			</div>
		);
	}

	return <PageLoader />;
}
