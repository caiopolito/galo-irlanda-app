import { BoardingPass } from "#/components/boarding-pass/BoardingPass";
import { Button } from "#/components/ui/Button";
import { HandNote } from "#/components/ui/HandNote";
import { links } from "#/config/links";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";
import type { SiteLinks } from "../types";
import styles from "./MemberCta.module.css";

function formatFee({ membershipFeeCents, membershipCurrency }: SiteLinks) {
	return membershipFeeCents === null
		? m.price_placeholder()
		: formatMoney(membershipFeeCents, membershipCurrency);
}

export function MemberCta({ settings }: { settings: SiteLinks }) {
	return (
		<section id="join" className={styles.section} aria-labelledby="join-title">
			<div className={styles.card}>
				<HandNote className={styles.note}>{m.cta_note()}</HandNote>
				<h2 id="join-title" className={styles.title}>
					{m.cta_title()}
				</h2>
				<div className={styles.passWrapper}>
					<BoardingPass passenger={m.your_name()} number="0001" />
				</div>
				<p className={styles.text}>{m.cta_text()}</p>
				<div className={styles.actions}>
					<Button href={links.becomeMember} arrow className={styles.action}>
						{m.want_to_join()}
					</Button>
					<span className={styles.price}>
						{m.from_price({ price: formatFee(settings) })}
					</span>
				</div>
			</div>
		</section>
	);
}
