import { Button } from "#/components/ui/Button";
import { Crest } from "#/components/ui/Crest";
import { Photo } from "#/components/ui/Photo";
import { Placeholder } from "#/components/ui/Placeholder";
import { links } from "#/config/links";
import { apiBaseUrl } from "#/lib/api";
import { getLocale } from "#/lib/locale";
import { formatDayMonth, formatDualTime, formatWeekdayLong } from "#/lib/time";
import { m } from "#/paraglide/messages.js";
import type { LandingContent } from "../types";
import styles from "./NextMatch.module.css";

export function NextMatch({
	match,
}: {
	match: NonNullable<LandingContent["nextMatch"]>;
}) {
	const kickoff = new Date(match.startsAt);
	const details = [
		{
			term: m.when(),
			value: `${formatWeekdayLong(kickoff, "dublin")}, ${formatDayMonth(kickoff, "dublin")}`,
		},
		{ term: m.kickoff(), value: formatDualTime(kickoff) },
		{ term: m.col_where(), value: match.place },
		...(match.homeTrip ? [{ term: m.home_trip(), value: match.homeTrip }] : []),
	];

	return (
		<section className={styles.section} aria-labelledby="proximo-jogo-title">
			<div className={styles.inner}>
				<span className={styles.label}>{m.gate_one()}</span>
				<h2 id="proximo-jogo-title" className={styles.title}>
					<Crest height={56} className={styles.crest} />
					{match.title}
				</h2>
				{match.photo ? (
					<Photo
						photo={match.photo}
						sizes="(min-width: 960px) 560px, 100vw"
						className={styles.photo}
					/>
				) : (
					<Placeholder
						tone="light"
						caption={m.pub_photo()}
						className={styles.photo}
					/>
				)}
				<dl className={styles.details}>
					{details.map((detail) => (
						<div key={detail.term}>
							<dt>{detail.term}</dt>
							<dd>{detail.value}</dd>
						</div>
					))}
				</dl>
				<div className={styles.actions}>
					<Button
						href={links.memberArea}
						variant="dark"
						className={styles.action}
					>
						{m.im_in()}
					</Button>
					<Button
						href={`${apiBaseUrl}/api/public/events.ics?slug=${match.slug}&ui-culture=${getLocale()}`}
						variant="outlineDark"
						className={styles.action}
					>
						{m.add_to_calendar()}
					</Button>
					{match.confirmed > 0 && (
						<span className={styles.count}>
							{m.confirmed_fans({ count: match.confirmed })}
						</span>
					)}
				</div>
			</div>
		</section>
	);
}
