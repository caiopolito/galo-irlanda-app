import { type ReactNode, useState } from "react";
import { m } from "#/paraglide/messages.js";
import styles from "./admin.module.css";

/**
 * Textos em inglês do conteúdo, todos opcionais (ADR 0032). Começa aberto quando algum já está
 * preenchido.
 */
export function EnglishFields({
	filled,
	children,
}: {
	filled: boolean;
	children: ReactNode;
}) {
	const [open] = useState(filled);
	return (
		<details className={styles.english} open={open}>
			<summary className={styles.englishSummary}>{m.adm_english()}</summary>
			<p className={styles.hint}>{m.adm_english_hint()}</p>
			<div className={styles.form}>{children}</div>
		</details>
	);
}
