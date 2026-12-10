import { createFileRoute, Link } from "@tanstack/react-router";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import styles from "#/features/account/privacy.module.css";
import { m } from "#/paraglide/messages.js";

/** Quem responde pelos dados. */
const CONTROLLER = "Galo Irlanda";
const CONTACT = "privacy@galoirlanda.com";

export const Route = createFileRoute("/privacy")({
	head: () => ({
		meta: [
			{ title: m.privacy_page_title() },
			{
				name: "description",
				content: m.privacy_description(),
			},
		],
	}),
	component: Privacy,
});

function Privacy() {
	return (
		<>
			<SiteHeader />
			<main className={styles.page}>
				<h1>{m.p_title()}</h1>
				<p>
					{m.p_who({ controller: CONTROLLER })}{" "}
					<a href={`mailto:${CONTACT}`}>{CONTACT}</a>.
				</p>

				<h2>{m.p_keep()}</h2>
				<ul>
					<li>
						<strong>{m.p_account_h()}</strong> {m.p_account()}
					</li>
					<li>
						<strong>{m.p_member_h()}</strong> {m.p_member()}
					</li>
					<li>
						<strong>{m.p_shop_h()}</strong> {m.p_shop()}
					</li>
					<li>
						<strong>{m.p_access_h()}</strong> {m.p_access()}
					</li>
				</ul>

				<h2>{m.p_why()}</h2>
				<p>{m.p_why_text()}</p>

				<h2>{m.p_processors()}</h2>
				<ul>
					<li>{m.p_stripe()}</li>
					<li>{m.p_aws()}</li>
					<li>{m.p_apple_iap()}</li>
					<li>{m.p_hosting()}</li>
					<li>{m.p_google()}</li>
					<li>{m.p_apple()}</li>
					<li>{m.p_sentry()}</li>
					<li>{m.p_social()}</li>
				</ul>

				<h2>{m.p_how_long()}</h2>
				<p>{m.p_how_long_text()}</p>

				<h2>{m.p_rights()}</h2>
				<ul>
					<li>
						{m.p_right_see()} <Link to="/account">{m.p_your_account()}</Link>.
					</li>
					<li>{m.p_right_delete()}</li>
					<li>{m.p_right_copy()}</li>
					<li>
						{m.p_right_complain()}{" "}
						<a href="https://www.dataprotection.ie">
							Data Protection Commission
						</a>
						.
					</li>
				</ul>
			</main>
			<SiteFooter />
		</>
	);
}
