import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useEffect, useRef } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { ApiError, api, unwrap } from "#/lib/api";
import { safeReturnPath } from "#/lib/return-path";

export const Route = createFileRoute("/sign-up/confirm")({
	ssr: false,
	validateSearch: (
		search: Record<string, unknown>,
	): { token?: string; returnTo?: string } => ({
		token: typeof search.token === "string" ? search.token : undefined,
		returnTo: safeReturnPath(search.returnTo),
	}),
	head: () => ({
		meta: [
			{ title: "Confirmar conta · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Confirm,
});

function Confirm() {
	const { token, returnTo } = Route.useSearch();
	const confirm = useMutation({
		mutationFn: (value: string) =>
			unwrap(api.POST("/api/auth/signup/confirm", { body: { token: value } })),
		// Carrega a página de novo, já com a sessão.
		onSuccess: () => window.location.replace(returnTo ?? "/account"),
		meta: { inlineError: true },
	});

	// O link só vale uma vez, mesmo com o StrictMode montando duas vezes.
	const started = useRef(false);
	useEffect(() => {
		if (!token || started.current) return;
		started.current = true;
		confirm.mutate(token);
	}, [token, confirm]);

	const error = confirm.error instanceof ApiError ? confirm.error : null;
	if (token && !confirm.isError) return <PageLoader />;

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<Notice tone="error">
					{!token
						? "Link incompleto. Abra o endereço que veio no e-mail."
						: (error?.field("token") ?? "Não deu pra confirmar agora.")}
				</Notice>
				<Link to="/sign-up" search={{ returnTo }}>
					Fazer o cadastro de novo
				</Link>
			</main>
		</>
	);
}
