// Horário Dublin/Brasília mora em @galo/shared (ADR 0034); o import de ./locale liga o idioma da tela.
import "./locale";

export {
	formatDayMonth,
	formatDualTime,
	formatTime,
	formatWeekdayLong,
	formatWeekdayShort,
	fromZonedInput,
	TIME_ZONES,
	toZonedInput,
	type Zone,
} from "@galo/shared";
