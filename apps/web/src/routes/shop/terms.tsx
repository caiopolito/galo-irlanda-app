import { createFileRoute, Link } from "@tanstack/react-router";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import styles from "#/features/account/privacy.module.css";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/terms")({
	head: () => ({ meta: [{ title: m.terms_page_title() }] }),
	component: Terms,
});

const SECTIONS = [
	{ title: m.terms_prices_h, text: m.terms_prices },
	{ title: m.terms_delivery_h, text: m.terms_delivery },
	{ title: m.terms_batch_h, text: m.terms_batch },
	{ title: m.terms_returns_h, text: m.terms_returns },
];

function Terms() {
	return (
		<>
			<SiteHeader />
			<main className={styles.page}>
				<h1>{m.shop_terms()}</h1>
				<p>{m.terms_who()}</p>
				{SECTIONS.map((section) => (
					<section key={section.title()}>
						<h2>{section.title()}</h2>
						<p>{section.text()}</p>
					</section>
				))}
				<p>
					<Link to="/privacy">{m.footer_privacy()}</Link>
				</p>
			</main>
			<SiteFooter />
		</>
	);
}
