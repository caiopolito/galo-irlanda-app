import { FlapTile } from "#/components/ui/FlapTile";
import { HandNote } from "#/components/ui/HandNote";
import { SectionHeader } from "#/components/ui/SectionHeader";
import { StatusPill } from "#/components/ui/StatusPill";
import { formatTime } from "#/lib/time";
import { useNow } from "#/lib/use-now";
import { m } from "#/paraglide/messages.js";
import { boardStatus } from "../board-status";
import type { BoardEvent } from "../types";
import styles from "./DepartureBoard.module.css";
import { WorldClocks } from "./WorldClocks";

export function DepartureBoard({ events }: { events: BoardEvent[] }) {
	const now = useNow();
	const rows = events.map((event) => ({
		event,
		time: formatTime(new Date(event.startsAt), "dublin"),
		status: boardStatus(event, now),
	}));

	return (
		<section
			id="matches"
			className={styles.section}
			aria-labelledby="matches-title"
		>
			<SectionHeader
				id="matches-title"
				title={m.board_title()}
				subtitle={m.board_subtitle()}
				aside={<WorldClocks />}
			/>

			<div className={styles.board}>
				{rows.length === 0 ? (
					<p className={styles.empty}>{m.board_empty()}</p>
				) : (
					<>
						<table className={styles.table}>
							<caption className="sr-only">{m.board_caption()}</caption>
							<colgroup>
								<col className={styles.colTime} />
								<col className={styles.colTitle} />
								<col className={styles.colVenue} />
								<col className={styles.colCity} />
								<col className={styles.colStatus} />
							</colgroup>
							<thead>
								<tr>
									<th scope="col">{m.col_time()}</th>
									<th scope="col">{m.col_title()}</th>
									<th scope="col">{m.col_where()}</th>
									<th scope="col">{m.col_city()}</th>
									<th scope="col">{m.col_status()}</th>
								</tr>
							</thead>
							<tbody>
								{rows.map(({ event, time, status }) => (
									<tr key={event.id}>
										<td>
											<FlapTile accent={status.boarding}>{time}</FlapTile>
										</td>
										<td>
											<FlapTile>{event.title}</FlapTile>
										</td>
										<td>
											<FlapTile>{event.place}</FlapTile>
										</td>
										<td>
											<FlapTile>{event.cityName}</FlapTile>
										</td>
										<td>
											<StatusPill
												tone={status.tone}
												clover={status.tone === "confirmed"}
												className={styles.fill}
											>
												{status.label}
											</StatusPill>
										</td>
									</tr>
								))}
							</tbody>
						</table>

						<ol className={styles.cards} aria-label={m.board_list()}>
							{rows.map(({ event, time, status }) => (
								<li key={event.id} className={styles.card}>
									<div className={styles.cardTiles}>
										<FlapTile size="sm" accent={status.boarding}>
											{time}
										</FlapTile>
										<FlapTile size="sm" className={styles.grow}>
											{event.title}
										</FlapTile>
									</div>
									<div className={styles.cardMeta}>
										<span>
											{event.place} · {event.cityName}
										</span>
										<StatusPill
											tone={status.tone}
											clover={status.tone === "confirmed"}
											size="sm"
										>
											{status.label}
										</StatusPill>
									</div>
								</li>
							))}
						</ol>
					</>
				)}
			</div>

			<HandNote tone="soft" className={styles.note}>
				{m.board_note()}
			</HandNote>
		</section>
	);
}
