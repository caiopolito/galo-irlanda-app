import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { ApiError, api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/unsubscribe")({
	ssr: false,
	validateSearch: (search: Record<string, unknown>): { token?: string } =>
		typeof search.token === "string" ? { token: search.token } : {},
	head: () => ({
		meta: [
			{ title: m.unsub_page_title() },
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
				<h1 className={styles.title}>{m.unsub_title()}</h1>
				{!token ? (
					<Notice tone="error">{m.incomplete_link()}</Notice>
				) : unsubscribe.isSuccess ? (
					<Notice tone="success">{m.unsub_done()}</Notice>
				) : (
					<>
						<p className={styles.lead}>{m.unsub_ask()}</p>
						{unsubscribe.isError && (
							<Notice tone="error">
								{error?.field("token") ?? m.unsub_failed()}
							</Notice>
						)}
						<AdminButton
							variant="primary"
							busy={unsubscribe.isPending}
							busyLabel={m.unsub_busy()}
							onClick={() => unsubscribe.mutate(token)}
						>
							{m.unsub_button()}
						</AdminButton>
					</>
				)}
				<Link to="/">{m.back_to_site()}</Link>
			</main>
		</>
	);
}
