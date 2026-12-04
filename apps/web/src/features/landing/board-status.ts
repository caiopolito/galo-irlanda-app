import type { StatusTone } from "#/components/ui/StatusPill";
import { m } from "#/paraglide/messages.js";
import type { BoardEvent } from "./types";

const BOARDING_BEFORE_MS = 6 * 60 * 60 * 1000;
const BOARDING_AFTER_MS = 3 * 60 * 60 * 1000;

export interface BoardStatus {
	tone: StatusTone;
	label: string;
	boarding: boolean;
}

/**
 * Selo do painel (docs/database/schema.md). "Embarcando" depende do relógio, por isso é calculado
 * aqui e só no navegador (`now` é null no HTML gerado no servidor).
 */
export function boardStatus(event: BoardEvent, now: Date | null): BoardStatus {
	const start = new Date(event.startsAt).getTime();
	switch (event.status) {
		case "cancelled":
			return { tone: "pending", label: m.status_cancelled(), boarding: false };
		case "postponed":
			return { tone: "muted", label: m.status_postponed(), boarding: false };
		case "voting":
			return { tone: "pending", label: m.status_voting(), boarding: false };
	}

	if (event.status === "confirmed" && now) {
		const diff = start - now.getTime();
		if (diff <= BOARDING_BEFORE_MS && diff >= -BOARDING_AFTER_MS) {
			return { tone: "boarding", label: m.status_boarding(), boarding: true };
		}
	}
	if (event.capacity !== null) {
		return {
			tone: "muted",
			label: m.status_spots({
				taken: event.spotsTaken,
				capacity: event.capacity,
			}),
			boarding: false,
		};
	}
	return event.status === "confirmed"
		? { tone: "confirmed", label: m.status_confirmed(), boarding: false }
		: { tone: "muted", label: m.status_scheduled(), boarding: false };
}
