import type { Schemas } from "@galo/api-client";
import {
	errorMessage,
	formatDayMonth,
	formatTime,
	formatWeekdayShort,
	type RsvpChoice,
	useMemberEvents,
	useSetRsvp,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { useState } from "react";
import {
	ActivityIndicator,
	RefreshControl,
	ScrollView,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../../src/lib/texts";
import { Button } from "../../src/ui/Button";
import { Rsvp } from "../../src/ui/Rsvp";

type Item = Schemas["ListMemberEventsItem"];

/** Jogos: o próximo embarque em destaque e todos os próximos eventos, cada um com "Vou / Talvez / Não vou". */
export default function Events() {
	const events = useMemberEvents();
	const [saved, setSaved] = useState(false);
	const rsvp = useSetRsvp({ onSuccess: () => setSaved(true) });

	// A resposta escolhida já aparece marcada enquanto a API grava; se der erro, volta a anterior.
	const answerOf = (item: Item) =>
		rsvp.isPending && rsvp.variables.id === item.id
			? rsvp.variables.answer
			: item.myAnswer;
	const answer = (id: string, choice: RsvpChoice) => {
		setSaved(false);
		rsvp.mutate({ id, answer: choice });
	};

	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<ScrollView
				contentContainerStyle={styles.content}
				refreshControl={
					<RefreshControl
						tintColor={colors.amber}
						refreshing={events.isRefetching}
						onRefresh={() => void events.refetch()}
					/>
				}
			>
				{events.data ? (
					<>
						<NextTrip
							next={events.data.next}
							current={events.data.next && answerOf(events.data.next)}
							busy={rsvp.isPending}
							onAnswer={answer}
						/>
						<Text style={styles.h2}>{texts.myTrips}</Text>
						{events.data.events.length === 0 && (
							<Text style={styles.text}>{texts.noEvents}</Text>
						)}
						{events.data.events.map((item) => (
							<Trip
								key={item.id}
								item={item}
								current={answerOf(item)}
								busy={rsvp.isPending}
								onAnswer={answer}
							/>
						))}
						{/* Aviso ao lado dos botões, como no resto do app: só um por vez. */}
						{rsvp.isError ? (
							<Text style={styles.error} accessibilityRole="alert">
								{errorMessage(rsvp.error)}
							</Text>
						) : (
							saved && (
								<Text style={styles.ok} accessibilityLiveRegion="polite">
									{texts.rsvpSaved}
								</Text>
							)
						)}
					</>
				) : events.isPending ? (
					<ActivityIndicator color={colors.amber} />
				) : (
					<>
						<Text style={styles.text}>{errorMessage(events.error)}</Text>
						<Button label={texts.retry} onPress={() => events.refetch()} />
					</>
				)}
			</ScrollView>
		</SafeAreaView>
	);
}

/** Horário sempre duplo (ADR 0009): Dublin e Brasília, cada um no seu fuso. */
function Clocks({ start }: { start: Date }) {
	return (
		<View style={styles.clocks}>
			<View style={styles.clock}>
				<Text style={styles.zone}>
					Dublin · {formatWeekdayShort(start, "dublin")}
				</Text>
				<Text style={[styles.time, styles.amber]}>
					{formatTime(start, "dublin")}
				</Text>
			</View>
			<View style={styles.clock}>
				<Text style={styles.zone}>BH · {formatWeekdayShort(start, "bh")}</Text>
				<Text style={styles.time}>{formatTime(start, "bh")}</Text>
			</View>
		</View>
	);
}

function NextTrip({
	next,
	current,
	busy,
	onAnswer,
}: {
	next: Item | null;
	current: RsvpChoice | null | undefined;
	busy: boolean;
	onAnswer: (id: string, answer: RsvpChoice) => void;
}) {
	return (
		<View style={styles.panel}>
			<Text style={styles.eyebrow}>{texts.nextTrip}</Text>
			{next ? (
				<>
					<Text style={styles.h1}>{next.title}</Text>
					<Clocks start={new Date(next.startsAt)} />
					<Text style={styles.text}>
						{next.place} · {next.cityName}.{" "}
						{next.going > 0 && texts.confirmed(next.going)}
					</Text>
					<Text style={styles.eyebrow}>{texts.youGoing}</Text>
					<Rsvp
						title={next.title}
						current={current}
						disabled={busy}
						onAnswer={(choice) => onAnswer(next.id, choice)}
					/>
				</>
			) : (
				<Text style={styles.text}>{texts.noNext}</Text>
			)}
		</View>
	);
}

function Trip({
	item,
	current,
	busy,
	onAnswer,
}: {
	item: Item;
	current: RsvpChoice | null | undefined;
	busy: boolean;
	onAnswer: (id: string, answer: RsvpChoice) => void;
}) {
	const start = new Date(item.startsAt);
	return (
		<View style={styles.trip}>
			<View style={styles.tripHead}>
				<View style={[styles.tile, current === "going" && styles.tileOn]}>
					<Text
						style={[styles.tileText, current === "going" && styles.tileTextOn]}
					>
						{formatWeekdayShort(start, "dublin")}
					</Text>
					<Text
						style={[styles.tileText, current === "going" && styles.tileTextOn]}
					>
						{formatDayMonth(start, "dublin")}
					</Text>
				</View>
				<View style={styles.tripInfo}>
					<Text style={styles.tripTitle}>{item.title}</Text>
					<Text style={styles.small}>
						{formatTime(start, "dublin")} Dublin · {formatTime(start, "bh")} BH
					</Text>
					<Text style={styles.small}>{item.place}</Text>
				</View>
			</View>
			<Rsvp
				title={item.title}
				current={current}
				disabled={busy}
				onAnswer={(choice) => onAnswer(item.id, choice)}
			/>
		</View>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { padding: 20, gap: 16 },
	panel: {
		gap: 14,
		padding: 20,
		borderRadius: 24,
		backgroundColor: colors.surface,
	},
	eyebrow: {
		color: colors.muted,
		fontFamily: "Figtree_700Bold",
		fontSize: 12,
		letterSpacing: 1,
		textTransform: "uppercase",
	},
	h1: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 28,
	},
	h2: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 22,
		marginTop: 8,
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	small: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 13,
	},
	clocks: { flexDirection: "row", gap: 12 },
	clock: {
		flex: 1,
		gap: 4,
		padding: 14,
		borderRadius: 16,
		backgroundColor: colors.bgDeep,
	},
	zone: { color: colors.muted, fontFamily: "Figtree_400Regular", fontSize: 13 },
	time: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 28,
		fontVariant: ["tabular-nums"],
	},
	amber: { color: colors.amber },
	trip: {
		gap: 12,
		padding: 16,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	tripHead: { flexDirection: "row", gap: 12, alignItems: "center" },
	tile: {
		alignItems: "center",
		minWidth: 64,
		paddingVertical: 8,
		borderRadius: 8,
		backgroundColor: colors.bgDeep,
	},
	tileOn: { backgroundColor: colors.amber },
	tileText: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 13,
		fontVariant: ["tabular-nums"],
	},
	tileTextOn: { color: colors.ink },
	tripInfo: { flex: 1, gap: 2 },
	tripTitle: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 16,
	},
	ok: { color: colors.green, fontFamily: "Figtree_700Bold" },
	error: { color: colors.amber, fontFamily: "Figtree_700Bold" },
});
