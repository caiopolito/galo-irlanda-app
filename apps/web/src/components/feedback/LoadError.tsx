import type { ReactNode } from "react";
import { BusyLabel } from "./BusyLabel";
import styles from "./feedback.module.css";

/** Falha ao carregar, sempre com saída: tentar de novo. */
export function LoadError({
	query,
	children = "Não deu pra carregar agora.",
}: {
	query: { refetch: () => unknown; isFetching: boolean };
	children?: ReactNode;
}) {
	return (
		<div className={styles.loadError} role="alert">
			<span>{children}</span>
			<button
				type="button"
				className={styles.retry}
				disabled={query.isFetching}
				onClick={() => query.refetch()}
			>
				<BusyLabel busy={query.isFetching}>Tentar de novo</BusyLabel>
			</button>
		</div>
	);
}
