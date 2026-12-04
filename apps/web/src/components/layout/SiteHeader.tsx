import { useLocation } from "@tanstack/react-router";
import { useState } from "react";
import { Brand } from "#/components/layout/Brand";
import { SectionLink } from "#/components/layout/SectionLink";
import { Button } from "#/components/ui/Button";
import { type ExternalLinks, externalLinks } from "#/config/links";
import { AccountMenu } from "#/features/account/AccountMenu";
import { cx } from "#/lib/cx";
import { useActiveSection } from "#/lib/scroll/use-active-section";
import styles from "./SiteHeader.module.css";

/** Na ordem em que as seções aparecem na página inicial: a marcação anda sempre para a frente. */
const NAV_ITEMS = [
	{ section: "partidas", label: "Jogos" },
	{ section: "cidades", label: "Pubs" },
	{ section: "torcida", label: "Da Torcida" },
	{ section: "fotos", label: "Fotos" },
];

/** As do menu e as que vêm depois: ao passar por estas, nada fica marcado. */
const PAGE_SECTIONS = [
	...NAV_ITEMS.map((item) => item.section),
	"escalas",
	"socio",
];

export function SiteHeader({
	external = externalLinks(),
}: {
	external?: ExternalLinks;
}) {
	const [menuOpen, setMenuOpen] = useState(false);
	const location = useLocation();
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
					id="menu-principal"
					aria-label="Principal"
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
							{item.label}
						</SectionLink>
					))}
				</nav>

				<div className={styles.actions}>
					<AccountMenu />
					<Button
						href={external.whatsappGroup}
						variant="light"
						size="md"
						arrow
						className={styles.cta}
					>
						Entrar no grupo
					</Button>
					<button
						type="button"
						aria-label={menuOpen ? "Fechar menu" : "Abrir menu"}
						aria-expanded={menuOpen}
						aria-controls="menu-principal"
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
