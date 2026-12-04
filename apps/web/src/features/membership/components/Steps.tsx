import { cx } from "#/lib/cx";
import { m } from "#/paraglide/messages.js";
import styles from "../membership.module.css";

/** Rótulo completo e o curto, para o celular. */
const STEPS = [
	[m.fare, m.step_fare_short],
	[m.step_details, m.step_details_short],
	[m.step_payment, m.step_pay_short],
] as const;

/** Etapas da adesão; a terceira acontece no Stripe. */
export function Steps({ current }: { current: 1 | 2 }) {
	return (
		<ol aria-label={m.steps()} className={styles.steps}>
			{STEPS.map(([label, short], index) => {
				const step = index + 1;
				return (
					<li
						key={index === 0 ? "fare" : index === 1 ? "details" : "payment"}
						aria-current={step === current ? "step" : undefined}
						className={cx(
							styles.step,
							step < current && styles.stepDone,
							step === current && styles.stepCurrent,
						)}
					>
						{step < current ? "✓" : `${step} ·`}{" "}
						<span className={styles.long}>{label()}</span>
						<span className={styles.short}>{short()}</span>
					</li>
				);
			})}
		</ol>
	);
}
