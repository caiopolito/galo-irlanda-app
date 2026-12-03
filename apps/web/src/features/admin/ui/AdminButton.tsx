import type { ButtonHTMLAttributes } from "react";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { cx } from "#/lib/cx";
import styles from "./admin.module.css";

interface AdminButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
	variant?: "primary" | "secondary" | "danger" | "ghost";
	selected?: boolean;
	busy?: boolean;
	/** Texto enquanto trabalha ("Excluindo…"). Sem ele, só a rodinha no lugar do rótulo. */
	busyLabel?: string;
}

export function AdminButton({
	variant = "secondary",
	selected = false,
	busy = false,
	busyLabel,
	className,
	children,
	disabled,
	type = "button",
	...rest
}: AdminButtonProps) {
	return (
		<button
			type={type}
			className={cx(
				styles.button,
				styles[variant],
				selected && styles.selected,
				className,
			)}
			disabled={disabled || busy}
			aria-busy={busy || undefined}
			{...rest}
		>
			<BusyLabel busy={busy} busyLabel={busyLabel}>
				{children}
			</BusyLabel>
		</button>
	);
}
