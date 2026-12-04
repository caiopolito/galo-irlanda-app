import { createFileRoute } from "@tanstack/react-router";
import { Logo } from "#/components/ui/Logo";
import styles from "#/features/member/signup.module.css";
import { api, unwrap } from "#/lib/api";
import { intlLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/card/$token")({
	loader: ({ params }) =>
		unwrap(
			api.GET("/api/public/card/{token}", {
				params: { path: { token: params.token } },
			}),
		),
	head: () => ({
		meta: [
			{ title: m.card_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: VerifyCard,
});

/** O que o pub parceiro vê ao ler o QR da carteirinha. */
function VerifyCard() {
	const card = Route.useLoaderData();
	const validUntil = card.validUntil
		? new Date(card.validUntil).toLocaleDateString(intlLocale(), {
				timeZone: "Europe/Dublin",
			})
		: null;

	return (
		<main className={styles.result}>
			<Logo size={72} />
			<div className={styles.verdict}>
				{!card.valid ? (
					<>
						<span className={styles.bad}>{m.card_invalid()}</span>
						<h1 className={styles.verdictTitle}>{m.card_not_member()}</h1>
						<p>{m.card_old()}</p>
					</>
				) : (
					<>
						<span className={card.isActive ? styles.ok : styles.bad}>
							{card.isActive ? m.card_ok() : m.card_pending()}
						</span>
						<h1 className={styles.verdictTitle}>{card.fullName}</h1>
						<p>
							{m.member_number({
								number: String(card.memberNumber).padStart(4, "0"),
							})}
							{validUntil &&
								card.isActive &&
								` · ${m.valid_until({ date: validUntil })}`}
						</p>
					</>
				)}
			</div>
			<p style={{ color: "var(--color-muted)", fontSize: 13 }}>
				{m.card_footer()}
			</p>
		</main>
	);
}
