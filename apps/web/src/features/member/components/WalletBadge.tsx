import { cx } from "#/lib/cx";
import { getLocale } from "#/lib/locale";
import styles from "./WalletBadge.module.css";

const FILES = import.meta.glob<string>("../../../assets/wallet/*.svg", {
	eager: true,
	query: "?url",
	import: "default",
});

export type WalletArt = "google-add" | "google-view" | "apple-add";

/**
 * O selo oficial no idioma da página, ou `undefined` se o arquivo não está no projeto. O do Google é sempre o
 * condensado (duas linhas): é o que fica do tamanho do selo da Apple.
 */
export function walletBadge(art: WalletArt) {
	const apple = art === "apple-add";
	const name = `${art}-${getLocale() === "en" ? "en" : "pt-BR"}${apple ? "" : "-condensed"}`;
	const src = FILES[`../../../assets/wallet/${name}.svg`];
	return src ? { src, apple } : undefined;
}

/** A arte oficial, sem retoque: só a altura é escolhida, a proporção é a dela. */
export function WalletBadge({
	badge,
	label,
}: {
	badge: { src: string; apple: boolean };
	label: string;
}) {
	return (
		<img
			className={cx(styles.badge, badge.apple && styles.apple)}
			src={badge.src}
			alt={label}
		/>
	);
}
