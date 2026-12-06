import type { Schemas } from "@galo/api-client";
import { errorMessage, useMemberPolls, useVote } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useState } from "react";
import {
	ActivityIndicator,
	Alert,
	Pressable,
	RefreshControl,
	ScrollView,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../../src/lib/texts";
import { rememberVote, savedVote } from "../../src/lib/votes";
import { Button } from "../../src/ui/Button";

type Poll = Schemas["ListMemberPollsItem"];

const closesIn = (iso: string) => {
	const days = Math.ceil((new Date(iso).getTime() - Date.now()) / 86_400_000);
	if (days <= 0) return texts.closesToday;
	return days === 1 ? texts.closesTomorrow : texts.closesIn(days);
};

/** Votações: uma de cada vez por cartão; voto confirmado antes de enviar, porque não dá para mudar. */
export default function Polls() {
	const polls = useMemberPolls();

	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<ScrollView
				contentContainerStyle={styles.content}
				refreshControl={
					<RefreshControl
						tintColor={colors.amber}
						refreshing={polls.isRefetching}
						onRefresh={() => void polls.refetch()}
					/>
				}
			>
				{polls.data ? (
					polls.data.length === 0 ? (
						<Text style={styles.text}>{texts.noPolls}</Text>
					) : (
						polls.data.map((poll) => <PollCard key={poll.id} poll={poll} />)
					)
				) : polls.isPending ? (
					<ActivityIndicator color={colors.amber} />
				) : (
					<>
						<Text style={styles.text}>{errorMessage(polls.error)}</Text>
						<Button label={texts.retry} onPress={() => polls.refetch()} />
					</>
				)}
			</ScrollView>
		</SafeAreaView>
	);
}

function PollCard({ poll }: { poll: Poll }) {
	// Em votação secreta a API não devolve o voto: o aparelho lembra para marcar o "✓ seu voto".
	const [remembered, setRemembered] = useState(() => savedVote(poll.id));
	const mine = poll.myOptionId ?? remembered;
	const vote = useVote(poll.id, {
		onSuccess: (optionId) => {
			setRemembered(optionId);
			void rememberVote(poll.id, optionId);
		},
	});
	const canVote = poll.isOpen && !poll.hasVoted && !vote.isSuccess;
	const total = poll.totalVotes ?? 0;

	const ask = (option: Poll["options"][number]) =>
		Alert.alert(texts.voteConfirmTitle(option.label), texts.voteConfirmBody, [
			{ text: texts.cancel, style: "cancel" },
			{ text: texts.vote, onPress: () => vote.mutate(option.id) },
		]);

	return (
		<View style={styles.card}>
			<Text style={styles.eyebrow}>
				{texts.poll} ·{" "}
				{poll.isOpen ? closesIn(poll.closesAt) : texts.pollClosed}
				{poll.isSecret && ` · ${texts.pollSecret}`}
			</Text>
			<Text style={styles.title}>{poll.title}</Text>
			{poll.description && <Text style={styles.text}>{poll.description}</Text>}
			<View style={styles.options}>
				{poll.options.map((option) => {
					const percent =
						total > 0 && option.votes != null
							? Math.round((option.votes / total) * 100)
							: 0;
					const isMine = option.id === mine;
					return (
						<Pressable
							key={option.id}
							accessibilityRole="button"
							accessibilityState={{
								disabled: !canVote || vote.isPending,
								selected: isMine,
							}}
							disabled={!canVote || vote.isPending}
							onPress={() => ask(option)}
							style={[styles.option, isMine && styles.optionMine]}
						>
							{option.votes != null && (
								<View
									style={[
										styles.bar,
										isMine && styles.barMine,
										{ width: `${percent}%` },
									]}
								/>
							)}
							<View style={styles.optionRow}>
								<Text style={styles.optionLabel}>
									{option.label}
									{isMine && ` ${texts.yourVote}`}
								</Text>
								{vote.isPending && vote.variables === option.id && (
									<ActivityIndicator color={colors.amber} />
								)}
								{option.votes != null && (
									<Text style={styles.optionLabel}>{percent}%</Text>
								)}
							</View>
						</Pressable>
					);
				})}
			</View>
			{canVote && <Text style={styles.eyebrow}>{texts.voteHint}</Text>}
			{vote.isError && (
				<Text style={styles.error} accessibilityRole="alert">
					{errorMessage(vote.error)}
				</Text>
			)}
			{vote.isSuccess && <Text style={styles.ok}>{texts.voteDone}</Text>}
			{poll.handNote && <Text style={styles.hand}>{poll.handNote}</Text>}
		</View>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { padding: 20, gap: 16 },
	card: {
		gap: 12,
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
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 24,
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	options: { gap: 8 },
	option: {
		minHeight: 52,
		justifyContent: "center",
		overflow: "hidden",
		borderRadius: 16,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	optionMine: { borderColor: colors.amber },
	bar: {
		position: "absolute",
		top: 0,
		bottom: 0,
		left: 0,
		backgroundColor: colors.line,
	},
	barMine: { backgroundColor: colors.amber, opacity: 0.35 },
	optionRow: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "space-between",
		gap: 8,
		paddingHorizontal: 16,
		paddingVertical: 12,
	},
	optionLabel: {
		flexShrink: 1,
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 15,
	},
	ok: { color: colors.green, fontFamily: "Figtree_700Bold" },
	error: { color: colors.amber, fontFamily: "Figtree_700Bold" },
	hand: {
		color: colors.amber,
		fontFamily: "ReenieBeanie_400Regular",
		fontSize: 24,
		transform: [{ rotate: "-2deg" }],
	},
});
