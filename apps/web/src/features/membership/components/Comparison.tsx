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
		{ label: "Carteirinha digital (QR + Google Wallet)", cell: () => "✓" },
		{ label: "Desconto nos pubs parceiros", cell: () => "✓" },
		{ label: "Voto nas decisões da torcida", cell: () => "✓" },
		{
			label: "Kit de boas-vindas",
			cell: (p) => (p.includesKit ? "✓" : "—"),
		},
		{
			label: "Cobrança",
			cell: (p) =>
				`${p.interval === "year" ? "Anual" : "Mensal"}${p.includesKit ? " + adesão única" : ""}`,
		},
		{
			label: "Pago no primeiro dia",
			cell: (p) =>
				p.includesKit
					? `${money(p.recurringCents, currency)} + ${money(p.kitCents, currency, PLACEHOLDER.joining)}`
					: money(p.recurringCents, currency),
		},
	];

	return (
		<section className={styles.comparison}>
			<h2 className={styles.h2}>O que vem em cada tarifa</h2>
			<div className={styles.tableWrap}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">Benefício</th>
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
