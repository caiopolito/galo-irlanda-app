import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { ApiError, api, unwrap } from "#/lib/api";

export const Route = createFileRoute("/descadastrar")({
	ssr: false,
	validateSearch: (search: Record<string, unknown>): { token?: string } =>
		typeof search.token === "string" ? { token: search.token } : {},
	head: () => ({
		meta: [
			{ title: "Parar de receber novidades · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Unsubscribe,
});

function Unsubscribe() {
	const { token } = Route.useSearch();
	const unsubscribe = useMutation({
		mutationFn: (value: string) =>
			unwrap(
				api.POST("/api/public/newsletter/unsubscribe", {
					body: { token: value },
				}),
			),
		meta: { inlineError: true },
	});
	const error =
		unsubscribe.error instanceof ApiError ? unsubscribe.error : null;

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<h1 className={styles.title}>Novidades por e-mail</h1>
				{!token ? (
					<Notice tone="error">
						Link incompleto. Abra o endereço que veio no e-mail.
					</Notice>
				) : unsubscribe.isSuccess ? (
					<Notice tone="success">
						Pronto: você não vai mais receber as novidades da torcida.
					</Notice>
				) : (
					<>
						<p className={styles.lead}>
							Quer parar de receber as novidades da torcida?
						</p>
						{unsubscribe.isError && (
							<Notice tone="error">
								{error?.field("token") ?? "Não deu certo. Tente de novo."}
							</Notice>
						)}
						<AdminButton
							variant="primary"
							busy={unsubscribe.isPending}
							busyLabel="Descadastrando…"
							onClick={() => unsubscribe.mutate(token)}
						>
							Parar de receber
						</AdminButton>
					</>
				)}
				<Link to="/">Voltar para o site</Link>
			</main>
		</>
	);
}
