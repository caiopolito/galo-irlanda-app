import { useSyncExternalStore } from "react";
import { cx } from "#/lib/cx";
import {
	dismissToast,
	getToasts,
	subscribeToasts,
} from "#/lib/feedback/toast-store";
import { m } from "#/paraglide/messages.js";
import styles from "./feedback.module.css";

const NONE: ReturnType<typeof getToasts> = [];

/** Avisos flutuantes no rodapé da tela: o retorno das ações aparece onde quer que a página esteja. */
export function Toaster() {
	const toasts = useSyncExternalStore(subscribeToasts, getToasts, () => NONE);
	// A região fica sempre no documento para o leitor de tela anunciar o que entrar nela.
	return (
		<div className={styles.toaster} aria-live="polite">
			{toasts.map((toast) => (
				<div
					key={toast.id}
					className={cx(styles.toast, styles[toast.tone])}
					role={toast.tone === "error" ? "alert" : undefined}
				>
					<span>{toast.message}</span>
					<button
						type="button"
						className={styles.close}
						aria-label={m.dismiss()}
						onClick={() => dismissToast(toast.id)}
					>
						✕
					</button>
				</div>
			))}
		</div>
	);
}
