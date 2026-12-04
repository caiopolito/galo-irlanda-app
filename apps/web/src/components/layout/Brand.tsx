import { Link } from "@tanstack/react-router";
import { Clover } from "#/components/ui/Clover";
import { Logo } from "#/components/ui/Logo";
import styles from "./Brand.module.css";

/** Logo e "Galo ☘ Irlanda", sempre levando à página inicial: a mesma marca em todos os cabeçalhos. */
export function Brand() {
	return (
		<Link to="/" className={styles.brand}>
			<Logo size={48} decorative className={styles.logo} />
			<span className={styles.wordmark}>
				Galo <Clover filled size={15} className={styles.clover} /> Irlanda
			</span>
		</Link>
	);
}
