import type { ReactNode } from "react";
import { m } from "#/paraglide/messages.js";
import { BusyLabel } from "./BusyLabel";
import styles from "./feedback.module.css";

/** Falha ao carregar, sempre com saída: tentar de novo. */
export function LoadError({
	query,
	children = m.load_error(),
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
				<BusyLabel busy={query.isFetching}>{m.try_again()}</BusyLabel>
			</button>
		</div>
	);
}
