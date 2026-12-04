import { cx } from "#/lib/cx";
import styles from "../membership.module.css";

/** Rótulo completo e o curto, para o celular. */
const STEPS = [
	["Tarifa", "Tarifa"],
	["Seus dados", "Dados"],
	["Pagamento", "Pagar"],
] as const;

/** Etapas da adesão; a terceira acontece no Stripe. */
export function Steps({ current }: { current: 1 | 2 }) {
	return (
		<ol aria-label="Etapas" className={styles.steps}>
			{STEPS.map(([label, short], index) => {
				const step = index + 1;
				return (
					<li
						key={label}
						aria-current={step === current ? "step" : undefined}
						className={cx(
							styles.step,
							step < current && styles.stepDone,
							step === current && styles.stepCurrent,
						)}
					>
						{step < current ? "✓" : `${step} ·`}{" "}
						<span className={styles.long}>{label}</span>
						<span className={styles.short}>{short}</span>
					</li>
				);
			})}
		</ol>
	);
}
