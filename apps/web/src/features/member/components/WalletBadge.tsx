import { getLocale } from "#/lib/locale";
import styles from "./WalletBadge.module.css";

// Os selos que existirem na pasta; o da Apple só entra depois de baixado (ver o README de lá).
const FILES = import.meta.glob<string>("../../../assets/wallet/*.svg", {
	eager: true,
	query: "?url",
	import: "default",
});

export type WalletArt = "google-add" | "google-view" | "apple-add";

const file = (name: string) => FILES[`../../../assets/wallet/${name}.svg`];

/** O selo oficial no idioma da página, ou `undefined` se o arquivo não está no projeto. */
export function walletBadge(art: WalletArt) {
	const name = `${art}-${getLocale() === "en" ? "en" : "pt-BR"}`;
	const src = file(name);
	return src ? { src, narrow: file(`${name}-condensed`) } : undefined;
}

/** A arte oficial, sem retoque. Em tela estreita, a versão condensada, para não encolher o selo. */
export function WalletBadge({
	badge,
	label,
}: {
	badge: { src: string; narrow: string | undefined };
	label: string;
}) {
	return (
		<picture>
			{badge.narrow && (
				<source media="(max-width: 420px)" srcSet={badge.narrow} />
			)}
			<img className={styles.badge} src={badge.src} alt={label} />
		</picture>
	);
}
