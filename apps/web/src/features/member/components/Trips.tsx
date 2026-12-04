import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { Spinner } from "#/components/feedback/Spinner";
import { FlapTile } from "#/components/ui/FlapTile";
import { api, apiBaseUrl, unwrap } from "#/lib/api";
import { getLocale } from "#/lib/locale";
import { formatDayMonth, formatTime, formatWeekdayShort } from "#/lib/time";
import { m } from "#/paraglide/messages.js";
import styles from "../member.module.css";
import { memberKeys } from "../useMember";

type Answer = Schemas["RsvpAnswer"];

const ANSWERS: { value: Answer; label: () => string }[] = [
	{ value: "going", label: m.me_going },
	{ value: "maybe", label: m.me_maybe },
	{ value: "not_going", label: m.me_not_this_time },
];

function useRsvp() {
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: ({ id, answer }: { id: string; answer: Answer }) =>
			unwrap(
				api.PUT("/api/member/events/{id}/rsvp", {
					params: { path: { id } },
					body: { answer },
				}),
			),
		onSuccess: () =>
			queryClient.invalidateQueries({ queryKey: memberKeys.events }),
		meta: { success: m.me_rsvp_saved() },
	});
}

/**
 * Resposta a mostrar num evento: a escolhida já aparece marcada enquanto a API grava; se der erro,
 * volta para a anterior.
 */
function useAnswer() {
	const rsvp = useRsvp();
	return {
		answer: rsvp.mutate,
		saving: rsvp.isPending,
		of: (id: string, saved: Answer | null | undefined) => {
			const sending = rsvp.isPending && rsvp.variables.id === id;
			return {
				current: sending ? rsvp.variables.answer : saved,
				sending,
			};
		},
	};
}

function useEvents() {
	return useQuery({
		queryKey: memberKeys.events,
		queryFn: () => unwrap(api.GET("/api/member/events")),
	});
}

/** "Seu próximo embarque" com o horário duplo e a pergunta "Você vai?". */
export function NextTrip() {
	const events = useEvents();
	const rsvp = useAnswer();
	const next = events.data?.next;

	if (!events.data) {
		return (
			<div className={styles.panel}>
				<span className={styles.eyebrow}>{m.me_next_trip()}</span>
				{events.isError ? <LoadError query={events} /> : <Skeleton lines={5} />}
			</div>
		);
	}

	if (!next) {
		return (
			<div className={styles.panel}>
				<span className={styles.eyebrow}>{m.me_next_trip()}</span>
				<p className={styles.text}>{m.me_no_next()}</p>
			</div>
		);
	}

	const start = new Date(next.startsAt);
	const mine = rsvp.of(next.id, next.myAnswer);
	return (
		<div className={styles.panel}>
			<span className={styles.eyebrow}>{m.me_next_trip()}</span>
			<h2 className={styles.h2Big}>{next.title}</h2>
			<div className={styles.clocks}>
				<div className={styles.clock}>
					<span className={styles.clockLabel}>
						Dublin · {formatWeekdayShort(start, "dublin")}
					</span>
					<span className={styles.clockTimeAccent}>
						{formatTime(start, "dublin")}
					</span>
				</div>
				<div className={styles.clock}>
					<span className={styles.clockLabel}>
						BH · {formatWeekdayShort(start, "bh")}
					</span>
					<span className={styles.clockTime}>{formatTime(start, "bh")}</span>
				</div>
			</div>
			<p className={styles.text}>
				{next.place} · {next.cityName}.{" "}
				{next.going > 0 && m.me_confirmed({ count: next.going })}
			</p>
			<span className={styles.eyebrow}>{m.me_you_going()}</span>
			<fieldset className={styles.rsvp}>
				<legend className="sr-only">{m.me_attendance()}</legend>
				{ANSWERS.map((option) => (
					<button
						key={option.value}
						type="button"
						aria-pressed={mine.current === option.value}
						aria-busy={
							(mine.sending && mine.current === option.value) || undefined
						}
						className={`${styles.rsvpOption} ${mine.current === option.value ? styles.rsvpSelected : ""}`}
						disabled={rsvp.saving}
						onClick={() => rsvp.answer({ id: next.id, answer: option.value })}
					>
						{option.label()}
						{mine.current === option.value &&
							(mine.sending ? <Spinner /> : " ✓")}
					</button>
				))}
			</fieldset>
		</div>
	);
}

/** "Meus embarques": todos os próximos eventos com a resposta do sócio. */
export function MyTrips() {
	const events = useEvents();
	const rsvp = useAnswer();
	const calendarUrl =
		`${apiBaseUrl || (typeof window !== "undefined" ? window.location.origin : "")}/api/public/events.ics?ui-culture=${getLocale()}`.replace(
			/^https?:/,
			"webcal:",
		);

	return (
		<section id="matches" className={styles.deepPanel}>
			<div className={styles.sectionHead}>
				<h2 className={styles.h2}>{m.me_my_trips()}</h2>
				<a href={calendarUrl} className={styles.link}>
					{m.me_sync_calendar()}
				</a>
			</div>
			{events.isPending && <Skeleton lines={4} />}
			{events.isError && <LoadError query={events} />}
			{events.data?.events.length === 0 && (
				<p className={styles.text}>{m.me_no_events()}</p>
			)}
			<ul className={styles.trips}>
				{events.data?.events.map((event) => {
					const start = new Date(event.startsAt);
					const mine = rsvp.of(event.id, event.myAnswer);
					return (
						<li key={event.id} className={styles.trip}>
							<FlapTile size="sm" accent={mine.current === "going"}>
								{formatWeekdayShort(start, "dublin")}{" "}
								{formatDayMonth(start, "dublin")}
							</FlapTile>
							<div className={styles.tripInfo}>
								<span className={styles.tripTitle}>{event.title}</span>
								<span className={styles.tripPlace}>
									{formatTime(start, "dublin")} · {event.place}
								</span>
							</div>
							<div
								className={styles.tripAnswer}
								role="radiogroup"
								aria-label={m.me_attendance_at({ title: event.title })}
							>
								{ANSWERS.map((option) => (
									<button
										key={option.value}
										type="button"
										aria-pressed={mine.current === option.value}
										aria-busy={
											(mine.sending && mine.current === option.value) ||
											undefined
										}
										className={`${styles.answerChip} ${mine.current === option.value ? styles.answerChipOn : ""}`}
										disabled={rsvp.saving}
										onClick={() =>
											rsvp.answer({ id: event.id, answer: option.value })
										}
									>
										{option.value === "not_going"
											? m.me_not_going()
											: option.label()}
										{mine.sending && mine.current === option.value && (
											<>
												{" "}
												<Spinner />
											</>
										)}
									</button>
								))}
							</div>
						</li>
					);
				})}
			</ul>
		</section>
	);
}
