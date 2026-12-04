import { useIsFetching, useIsMutating } from "@tanstack/react-query";
import { useRouterState } from "@tanstack/react-router";
import { useDelayed } from "#/lib/use-delayed";
import { m } from "#/paraglide/messages.js";
import styles from "./feedback.module.css";

/**
 * Faixa âmbar no topo enquanto algo está em andamento: troca de página, primeira carga de dados
 * ou uma ação enviada. Atualização em segundo plano de dado que já está na tela não conta.
 */
export function ProgressBar() {
	const navigating = useRouterState({ select: (state) => state.isLoading });
	const loading = useIsFetching({
		predicate: (query) => query.state.data === undefined,
	});
	const saving = useIsMutating();
	const visible = useDelayed(navigating || loading > 0 || saving > 0, 150);

	if (!visible) return null;
	return (
		<div
			className={styles.progress}
			role="progressbar"
			aria-label={m.loading()}
		/>
	);
}
