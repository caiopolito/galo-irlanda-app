import { useShopProducts } from "@galo/shared";
import { Link, useLocation } from "@tanstack/react-router";
import { useState } from "react";
import { Brand } from "#/components/layout/Brand";
import { VisitorLanguageMenu } from "#/components/layout/LanguageMenu";
import { SectionLink } from "#/components/layout/SectionLink";
import { Button } from "#/components/ui/Button";
import { links } from "#/config/links";
import { AccountMenu } from "#/features/account/AccountMenu";
import { cx } from "#/lib/cx";
import { useActiveSection } from "#/lib/scroll/use-active-section";
import { m } from "#/paraglide/messages.js";
import styles from "./SiteHeader.module.css";

/** Na ordem em que as seções aparecem na página inicial: a marcação anda sempre para a frente. */
const NAV_ITEMS = [
	{ section: "matches", label: m.nav_matches },
	{ section: "pubs", label: m.nav_pubs },
	{ section: "news", label: m.nav_news },
	{ section: "photos", label: m.nav_photos },
];

/** As do menu e as que vêm depois: ao passar por estas, nada fica marcado. */
const PAGE_SECTIONS = [
	...NAV_ITEMS.map((item) => item.section),
	"timeline",
	"join",
];

export function SiteHeader() {
	const [menuOpen, setMenuOpen] = useState(false);
	const location = useLocation();
	// A loja só aparece no menu quando há o que vender.
	const selling = Boolean(useShopProducts().data?.products.length);
	const current = useActiveSection(
		PAGE_SECTIONS,
		location.hash || undefined,
		location.pathname === "/",
	);

	return (
		<header className={styles.header}>
			<div className={styles.inner}>
				<Brand />

				<nav
					id="main-menu"
					aria-label={m.nav_main()}
					className={cx(styles.nav, menuOpen && styles.navOpen)}
				>
					{NAV_ITEMS.map((item) => (
						<SectionLink
							key={item.section}
							page="/"
							section={item.section}
							active={current === item.section}
							className={styles.navLink}
							activeClassName={styles.navLinkActive}
							onFollow={() => setMenuOpen(false)}
						>
							{item.label()}
						</SectionLink>
					))}
					{selling && (
						<Link
							to="/shop"
							className={styles.navLink}
							activeProps={{
								className: cx(styles.navLink, styles.navLinkActive),
							}}
							onClick={() => setMenuOpen(false)}
						>
							{m.nav_shop()}
						</Link>
					)}
					{/* No celular a troca de idioma mora dentro do menu: no topo não cabe. */}
					<span className={styles.narrowOnly}>
						<VisitorLanguageMenu align="start" />
					</span>
				</nav>

				<div className={styles.actions}>
					<span className={styles.wideOnly}>
						<VisitorLanguageMenu />
					</span>
					<AccountMenu />
					<Button
						href={links.group}
						variant="light"
						size="md"
						arrow
						className={styles.cta}
					>
						{m.join_group()}
					</Button>
					<button
						type="button"
						aria-label={menuOpen ? m.menu_close() : m.menu_open()}
						aria-expanded={menuOpen}
						aria-controls="main-menu"
						className={cx(styles.iconButton, styles.menuButton)}
						onClick={() => setMenuOpen((open) => !open)}
					>
						<svg
							width="20"
							height="20"
							viewBox="0 0 24 24"
							fill="none"
							stroke="currentColor"
							strokeWidth="2"
							strokeLinecap="round"
							aria-hidden="true"
						>
							{menuOpen ? (
								<path d="M6 6l12 12M18 6L6 18" />
							) : (
								<path d="M4 8h16M4 16h11" />
							)}
						</svg>
					</button>
				</div>
			</div>
		</header>
	);
}
