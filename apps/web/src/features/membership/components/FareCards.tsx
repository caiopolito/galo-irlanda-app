import { Clover } from "#/components/ui/Clover";
import { cx } from "#/lib/cx";
import styles from "../membership.module.css";
import {
	money,
	PLACEHOLDER,
	PLAN_LETTERS,
	PLAN_NAMES,
	type Plan,
	type PlanId,
	period,
	yearlySaving,
} from "../plans";

interface FareCardsProps {
	plans: readonly Plan[];
	currency: string;
	selected: PlanId;
	onSelect: (plan: PlanId) => void;
	kitContents: string | null;
	kitDelivery: string | null;
}

/** As tarifas como "classes" de passagem. A escolha é um grupo de rádios nativo. */
export function FareCards({
	plans,
	currency,
	selected,
	onSelect,
	kitContents,
	kitDelivery,
}: FareCardsProps) {
	const saving = yearlySaving(plans);
	const kitPerks = [
		`Kit de boas-vindas: ${kitContents ?? PLACEHOLDER.kitContents}`,
		kitDelivery ?? PLACEHOLDER.kitDelivery,
	];
	const savingText = saving
		? `Economize ${money(saving.cents, currency)} (≈ ${saving.percent}%) por ano`
		: "Um pagamento por ano";

	const copy = (plan: Plan) => {
		const joining = money(plan.kitCents, currency, PLACEHOLDER.joining);
		switch (plan.plan) {
			case "monthly":
				return {
					blurb: "Para começar já: paga mês a mês e cancela quando quiser.",
					note: "Renova todo mês",
					perks: [
						"Carteirinha digital com QR",
						"Desconto nos pubs parceiros",
						"Voto nas decisões da torcida",
					],
				};
			case "monthly_kit":
				return {
					blurb:
						"A mensal de sempre, com o kit de boas-vindas da torcida na adesão.",
					note: `+ ${joining} uma vez, na adesão`,
					perks: ["Tudo da Mensal", ...kitPerks],
				};
			case "yearly":
				return {
					blurb: "Um pagamento por ano, mais barato que 12 meses na Mensal.",
					note: savingText,
					perks: [
						"Tudo da Mensal",
						"Uma cobrança só por ano",
						"Cancele quando quiser; vale até o fim do ano pago",
					],
				};
			case "yearly_kit":
				return {
					blurb:
						"O preço da Anual, com o kit de boas-vindas da torcida na adesão.",
					note: `+ ${joining} uma vez, na adesão`,
					perks: ["Tudo da Anual", ...kitPerks],
				};
		}
	};

	return (
		<fieldset className={styles.fares}>
			<legend className="sr-only">Tarifas</legend>
			{plans.map((plan) => {
				const { blurb, note, perks } = copy(plan);
				const checked = plan.plan === selected;
				return (
					<label
						key={plan.plan}
						className={cx(styles.fare, checked && styles.fareSelected)}
					>
						<input
							type="radio"
							name="tarifa"
							value={plan.plan}
							checked={checked}
							onChange={() => onSelect(plan.plan)}
							className="sr-only"
						/>
						{plan.plan === "yearly" && (
							<span className={styles.seal}>
								<Clover filled size={14} />
								melhor preço
							</span>
						)}
						<span className={styles.fareHead}>
							<span className={styles.flaps} aria-hidden="true">
								{PLAN_LETTERS[plan.plan].map((letter, index) => (
									// biome-ignore lint/suspicious/noArrayIndexKey: letras fixas, podem repetir
									<span key={index} className={styles.flap}>
										{letter}
									</span>
								))}
							</span>
							<span className={styles.fareName}>{PLAN_NAMES[plan.plan]}</span>
							<span className={styles.blurb}>{blurb}</span>
							<span className={styles.price}>
								{money(plan.recurringCents, currency)}
								<small>{period(plan)}</small>
							</span>
							<span className={styles.note}>{note}</span>
						</span>
						<span className={styles.tear} aria-hidden="true" />
						<span className={styles.fareBody}>
							<span className={styles.perks}>
								{perks.map((perk) => (
									<span key={perk} className={styles.perk}>
										<Clover filled size={14} className={styles.clover} />
										{perk}
									</span>
								))}
							</span>
							<span className={styles.pick} aria-hidden="true">
								{checked
									? "✓ Tarifa escolhida"
									: `Escolher ${PLAN_NAMES[plan.plan]}`}
							</span>
						</span>
					</label>
				);
			})}
		</fieldset>
	);
}
