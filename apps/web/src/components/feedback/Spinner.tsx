import styles from "./feedback.module.css";

/** Rodinha de "estou trabalhando". Decorativa: quem usa informa o estado em texto ou `aria-busy`. */
export function Spinner() {
	return <span className={styles.spinner} aria-hidden="true" />;
}
