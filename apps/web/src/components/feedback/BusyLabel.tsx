import type { ReactNode } from "react";
import styles from "./feedback.module.css";
import { Spinner } from "./Spinner";

/**
 * Conteúdo de um botão ocupado. Com `busyLabel`, mostra a rodinha e o texto; sem ele, a rodinha
 * cobre o rótulo, que continua ocupando o espaço (o botão não muda de largura).
 */
export function BusyLabel({
	busy,
	busyLabel,
	children,
}: {
	busy: boolean;
	busyLabel?: string;
	children: ReactNode;
}) {
	if (!busy) return children;
	if (busyLabel)
		return (
			<span className={styles.busy}>
				<Spinner />
				{busyLabel}
			</span>
		);
	return (
		<span className={styles.busyCover}>
			<span className={styles.busyHidden}>{children}</span>
			<span className={styles.busyCenter}>
				<Spinner />
			</span>
		</span>
	);
}
