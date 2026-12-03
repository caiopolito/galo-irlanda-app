import { useDelayed } from "#/lib/use-delayed";
import styles from "./feedback.module.css";
import { Spinner } from "./Spinner";

/** Carregamento de uma tela inteira. A API dorme quando ociosa (ADR 0007): se demorar, avisa. */
export function PageLoader() {
	const slow = useDelayed(true, 4000);
	return (
		<output className={styles.pageLoader}>
			<Spinner />
			<span>{slow ? "A API tá acordando, só um cadinho…" : "Carregando…"}</span>
		</output>
	);
}
