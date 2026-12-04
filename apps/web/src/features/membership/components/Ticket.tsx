import { Link } from "@tanstack/react-router";
import { m } from "#/paraglide/messages.js";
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
					<span>{m.boarding_pass()}</span>
					<span>{m.fare()}</span>
				</span>
				<span className={styles.route}>
					<span className={styles.dub}>DUB</span>
					<span aria-hidden="true">⇢</span>
					<span>CNF</span>
				</span>
				<span className={styles.chosen}>
					<span>
						<small>{m.chosen_fare()}</small>
						<strong>{PLAN_NAMES[plan.plan]}</strong>
					</span>
					<Link
						to="/join"
						search={{ plan: plan.plan, ref: referral }}
						className={styles.swap}
					>
						{m.change()}
					</Link>
				</span>
			</div>
			<div className={styles.ticketTear} aria-hidden="true" />
			<dl className={styles.bill}>
				<div>
					<dt>{yearly ? m.first_year() : m.first_month()}</dt>
					<dd>{recurring}</dd>
				</div>
				{plan.includesKit && (
					<div>
						<dt>{m.joining_with_kit()}</dt>
						<dd>{money(plan.kitCents, currency, PLACEHOLDER.joining)}</dd>
					</div>
				)}
				<div className={styles.today}>
					<dt>{m.today()}</dt>
					<dd>{money(firstCharge(plan), currency, PLACEHOLDER.total)}</dd>
				</div>
				<div>
					<dt>{yearly ? m.then_year() : m.then_month()}</dt>
					<dd>{recurring}</dd>
				</div>
			</dl>
		</div>
	);
}
