import { Button } from "#/components/ui/Button";
import { Clover } from "#/components/ui/Clover";
import { HandNote } from "#/components/ui/HandNote";
import { Photo } from "#/components/ui/Photo";
import { Placeholder } from "#/components/ui/Placeholder";
import { formatDualTime, formatWeekdayShort } from "#/lib/time";
import { m } from "#/paraglide/messages.js";
import type { LandingContent } from "../types";
import styles from "./Hero.module.css";

interface HeroProps {
	photo: LandingContent["hero"];
	nextMatch: LandingContent["nextMatch"];
}

export function Hero({ photo, nextMatch }: HeroProps) {
	const kickoff = nextMatch && new Date(nextMatch.startsAt);

	return (
		<section className={styles.hero} aria-labelledby="hero-title">
			<div className={styles.intro}>
				<span className={styles.eyebrow}>
					<Clover filled size={14} className={styles.eyebrowClover} />
					{m.hero_eyebrow()}
				</span>
				<h1 id="hero-title" className={styles.title}>
					{m.hero_title()}
				</h1>
				<HandNote underline="clover">{m.hero_note()}</HandNote>
				<p className={styles.lead}>{m.hero_lead()}</p>
			</div>

			<div className={styles.media}>
				{photo ? (
					<Photo
						photo={photo}
						sizes="(min-width: 960px) 560px, 100vw"
						priority
						className={styles.photo}
					/>
				) : (
					<Placeholder caption={m.hero_photo()} className={styles.photo} />
				)}
				{nextMatch && kickoff && (
					<div className={styles.nextCard}>
						<span className={styles.nextLabel}>
							<Clover filled size={12} className={styles.nextClover} />
							{m.next_departure()}
						</span>
						<span className={styles.nextTitle}>{nextMatch.title}</span>
						<span className={styles.nextTime}>
							{formatWeekdayShort(kickoff, "dublin")} ·{" "}
							{formatDualTime(kickoff)}
						</span>
					</div>
				)}
				<div className={styles.stamp} aria-hidden="true">
					<span className={styles.stampRoute}>DUB ⇄ CNF</span>
					<span className={styles.stampKm}>{m.stamp_km()}</span>
					<span className={styles.stampText}>{m.stamp_text()}</span>
				</div>
			</div>

			<div className={styles.actions}>
				<Button href="#matches" arrow className={styles.primary}>
					{m.see_next_match()}
				</Button>
				<Button href="/join" variant="link">
					{m.want_to_join()}
				</Button>
			</div>
		</section>
	);
}
