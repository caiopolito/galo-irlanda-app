import { createFileRoute, Link } from "@tanstack/react-router";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import { Button } from "#/components/ui/Button";
import { HandNote } from "#/components/ui/HandNote";
import styles from "#/features/member/signup.module.css";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/join/thanks")({
	head: () => ({
		meta: [
			{ title: m.thanks_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Thanks,
});

function Thanks() {
	return (
		<>
			<SiteHeader />
			<main className={styles.result}>
				<HandNote underline>{m.thanks_note()}</HandNote>
				<h1 className={styles.title}>{m.welcome()}</h1>
				<p className={styles.lead}>{m.thanks_lead()}</p>
				<Button href="/sign-in" arrow>
					{m.enter_member_area()}
				</Button>
				<Link to="/" style={{ color: "var(--color-text-soft)" }}>
					{m.back_to_site()}
				</Link>
			</main>
			<SiteFooter />
		</>
	);
}
