import type { Schemas } from "@galo/api-client";
import { intlLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";
import styles from "../member.module.css";

function greeting(now: Date) {
	const hour = Number(
		new Intl.DateTimeFormat("en-GB", {
			timeZone: "Europe/Dublin",
			hour: "2-digit",
			hourCycle: "h23",
		}).format(now),
	);
	if (hour >= 5 && hour < 12) return m.me_morning();
	if (hour >= 12 && hour < 18) return m.me_afternoon();
	return m.me_evening();
}

export function Greeting({
	me,
}: {
	me: Schemas["GetMemberDashboardResponse"];
}) {
	const since = new Intl.DateTimeFormat(intlLocale(), {
		month: "short",
		year: "numeric",
		timeZone: "Europe/Dublin",
	})
		.format(new Date(me.joinedAt))
		.replace(".", "");
	const active = me.membership.isActive;

	return (
		<section
			style={{
				display: "flex",
				flexWrap: "wrap",
				alignItems: "flex-end",
				justifyContent: "space-between",
				gap: 20,
			}}
		>
			<div style={{ display: "flex", flexDirection: "column", gap: 8 }}>
				<span
					style={{
						fontFamily: "var(--font-hand)",
						fontSize: 30,
						color: "var(--color-amber)",
						transform: "rotate(-2deg)",
						alignSelf: "flex-start",
						lineHeight: 1,
					}}
				>
					{m.me_greeting_note()}
				</span>
				<h1 className={styles.h1}>
					{greeting(new Date())}, {me.displayName}.
				</h1>
				<p className={styles.muted} style={{ margin: 0, fontSize: 17 }}>
					{m.me_since({
						number: String(me.memberNumber).padStart(4, "0"),
						since,
					})}
				</p>
			</div>
			<div className={styles.chips}>
				<span className={styles.chip}>
					<span
						className={`${styles.dot} ${active ? styles.dotOk : styles.dotWarning}`}
					/>
					{active ? m.me_fee_ok() : m.me_fee_pending()}
				</span>
				<span className={styles.chip}>
					{me.attended === 1
						? m.me_attended_one({ count: me.attended })
						: m.me_attended_many({ count: me.attended })}
				</span>
			</div>
		</section>
	);
}
