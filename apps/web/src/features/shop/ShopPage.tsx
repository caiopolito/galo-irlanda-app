import type { ReactNode } from "react";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import styles from "./shop.module.css";

/** Cabeçalho e rodapé do site em volta das telas da loja. */
export function ShopPage({
	narrow = false,
	children,
}: {
	narrow?: boolean;
	children: ReactNode;
}) {
	return (
		<>
			<SiteHeader />
			<main className={narrow ? styles.narrow : styles.page}>{children}</main>
			<SiteFooter />
		</>
	);
}
