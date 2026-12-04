import { m } from "#/paraglide/messages.js";
import styles from "../membership.module.css";
import { money, PLACEHOLDER, PLAN_NAMES, type Plan } from "../plans";

/** "O que vem em cada tarifa": só no desktop; no celular os cartões já dizem tudo. */
export function Comparison({
	plans,
	currency,
}: {
	plans: readonly Plan[];
	currency: string;
}) {
	const rows: { label: string; cell: (plan: Plan) => string }[] = [
		{ label: m.row_card(), cell: () => "✓" },
		{ label: m.perk_pubs(), cell: () => "✓" },
		{ label: m.perk_vote(), cell: () => "✓" },
		{
			label: m.row_kit(),
			cell: (p) => (p.includesKit ? "✓" : "—"),
		},
		{
			label: m.row_billing(),
			cell: (p) =>
				`${p.interval === "year" ? m.billing_yearly() : m.billing_monthly()}${p.includesKit ? m.plus_joining() : ""}`,
		},
		{
			label: m.row_first(),
			cell: (p) =>
				p.includesKit
					? `${money(p.recurringCents, currency)} + ${money(p.kitCents, currency, PLACEHOLDER.joining)}`
					: money(p.recurringCents, currency),
		},
	];

	return (
		<section className={styles.comparison}>
			<h2 className={styles.h2}>{m.compare_title()}</h2>
			<div className={styles.tableWrap}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.benefit()}</th>
							{plans.map((p) => (
								<th key={p.plan} scope="col">
									{PLAN_NAMES[p.plan]}
								</th>
							))}
						</tr>
					</thead>
					<tbody>
						{rows.map((row) => (
							<tr key={row.label}>
								<th scope="row">{row.label}</th>
								{plans.map((p) => (
									<td key={p.plan}>{row.cell(p)}</td>
								))}
							</tr>
						))}
					</tbody>
				</table>
			</div>
		</section>
	);
}
