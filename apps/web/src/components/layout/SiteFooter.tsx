import { Clover } from "#/components/ui/Clover";
import { Logo } from "#/components/ui/Logo";
import { type ExternalLinks, externalLinks, links } from "#/config/links";
import { localePath } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";
import styles from "./SiteFooter.module.css";

export function SiteFooter({
	external = externalLinks(),
}: {
	external?: ExternalLinks;
}) {
	const footerLinks = [
		{ href: external.instagram, label: "Instagram" },
		{ href: links.group, label: "WhatsApp" },
		{ href: links.partnerPubs, label: m.footer_pubs() },
		{ href: external.contact, label: m.footer_contact() },
		{ href: "/privacy", label: m.footer_privacy() },
	];

	return (
		<footer className={styles.footer}>
			<div className={styles.inner}>
				<p className={styles.tagline}>
					<Logo size={56} />
					{m.footer_tagline()}
					<Clover size={26} className={styles.clover} />
				</p>
				<nav aria-label={m.footer_nav()} className={styles.nav}>
					{footerLinks.map((link) => (
						<a
							key={link.href}
							href={localePath(link.href)}
							className={styles.link}
						>
							{link.label}
						</a>
					))}
				</nav>
				<p className={styles.legal}>{m.legal_notice()}</p>
			</div>
		</footer>
	);
}
