import { Clover } from "#/components/ui/Clover";
import { cx } from "#/lib/cx";
import { m } from "#/paraglide/messages.js";
import styles from "../membership.module.css";
import {
	money,
	PLACEHOLDER,
	PLAN_NAMES,
	type Plan,
	type PlanId,
	period,
	planLetters,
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
		m.kit_perk({ contents: kitContents ?? PLACEHOLDER.kitContents }),
		kitDelivery ?? PLACEHOLDER.kitDelivery,
	];
	const savingText = saving
		? m.saving({
				amount: money(saving.cents, currency),
				percent: saving.percent,
			})
		: m.one_payment();

	const copy = (plan: Plan) => {
		const joining = money(plan.kitCents, currency, PLACEHOLDER.joining);
		switch (plan.plan) {
			case "monthly":
				return {
					blurb: m.blurb_monthly(),
					note: m.renews_monthly(),
					perks: [m.perk_card(), m.perk_pubs(), m.perk_vote()],
				};
			case "monthly_kit":
				return {
					blurb: m.blurb_monthly_kit(),
					note: m.once_joining({ amount: joining }),
					perks: [m.all_monthly(), ...kitPerks],
				};
			case "yearly":
				return {
					blurb: m.blurb_yearly(),
					note: savingText,
					perks: [m.all_monthly(), m.perk_once(), m.perk_cancel()],
				};
			case "yearly_kit":
				return {
					blurb: m.blurb_yearly_kit(),
					note: m.once_joining({ amount: joining }),
					perks: [m.all_yearly(), ...kitPerks],
				};
		}
	};

	return (
		<fieldset className={styles.fares}>
			<legend className="sr-only">{m.fares()}</legend>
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
							name="plan"
							value={plan.plan}
							checked={checked}
							onChange={() => onSelect(plan.plan)}
							className="sr-only"
						/>
						{plan.plan === "yearly" && (
							<span className={styles.seal}>
								<Clover filled size={14} />
								{m.best_price()}
							</span>
						)}
						<span className={styles.fareHead}>
							<span className={styles.flaps} aria-hidden="true">
								{planLetters(plan.plan).map((letter, index) => (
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
									? m.fare_picked()
									: m.choose_fare({ name: PLAN_NAMES[plan.plan] })}
							</span>
						</span>
					</label>
				);
			})}
		</fieldset>
	);
}
