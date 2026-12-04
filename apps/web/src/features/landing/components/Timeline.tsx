import { m } from "#/paraglide/messages.js";
import type { LandingContent } from "../types";
import styles from "./Timeline.module.css";

export function Timeline({
	milestones,
}: {
	milestones: LandingContent["milestones"];
}) {
	if (milestones.length === 0) return null;

	return (
		<section
			id="timeline"
			className={styles.section}
			aria-labelledby="timeline-title"
		>
			<h2 id="timeline-title" className={styles.title}>
				{m.timeline_title()}
			</h2>
			<ol className={styles.list}>
				{milestones.map((milestone) => (
					<li
						key={`${milestone.year}-${milestone.text}`}
						className={styles.item}
					>
						<span className={styles.year}>{milestone.year}</span>
						<span className={styles.text}>{milestone.text}</span>
					</li>
				))}
			</ol>
		</section>
	);
}
