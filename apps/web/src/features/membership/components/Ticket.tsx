import { Link } from "@tanstack/react-router";
import styles from "../membership.module.css";
import {
	firstCharge,
	money,
	PLACEHOLDER,
	PLAN_NAMES,
	type Plan,
} from "../plans";

/** Resumo da tarifa em formato de cartão de embarque, sobre papel. */
export function Ticket({
	plan,
	currency,
	referral,
}: {
	plan: Plan;
	currency: string;
	referral?: string;
}) {
	const yearly = plan.interval === "year";
	const recurring = money(plan.recurringCents, currency);

	return (
		<div className={styles.ticket}>
			<div className={styles.ticketBand} aria-hidden="true" />
			<div className={styles.ticketTop}>
				<span className={styles.ticketKicker}>
					<span>Cartão de embarque</span>
					<span>Tarifa</span>
				</span>
				<span className={styles.route}>
					<span className={styles.dub}>DUB</span>
					<span aria-hidden="true">⇢</span>
					<span>CNF</span>
				</span>
				<span className={styles.chosen}>
					<span>
						<small>Tarifa escolhida</small>
						<strong>{PLAN_NAMES[plan.plan]}</strong>
					</span>
					<Link
						to="/seja-socio"
						search={{ tarifa: plan.plan, ref: referral }}
						className={styles.swap}
					>
						Trocar
					</Link>
				</span>
			</div>
			<div className={styles.ticketTear} aria-hidden="true" />
			<dl className={styles.bill}>
				<div>
					<dt>{yearly ? "1º ano" : "1º mês"}</dt>
					<dd>{recurring}</dd>
				</div>
				{plan.includesKit && (
					<div>
						<dt>Adesão com kit de boas-vindas (uma vez)</dt>
						<dd>{money(plan.kitCents, currency, PLACEHOLDER.joining)}</dd>
					</div>
				)}
				<div className={styles.today}>
					<dt>Hoje</dt>
					<dd>{money(firstCharge(plan), currency, PLACEHOLDER.total)}</dd>
				</div>
				<div>
					<dt>{yearly ? "Depois, todo ano" : "Depois, todo mês"}</dt>
					<dd>{recurring}</dd>
				</div>
			</dl>
		</div>
	);
}
