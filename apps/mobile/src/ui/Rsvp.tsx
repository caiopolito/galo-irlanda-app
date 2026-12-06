import type { RsvpChoice } from "@galo/shared";
import { colors } from "@galo/tokens";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { texts } from "../lib/texts";

const OPTIONS: { value: RsvpChoice; label: () => string }[] = [
	{ value: "going", label: () => texts.going },
	{ value: "maybe", label: () => texts.maybe },
	{ value: "not_going", label: () => texts.notGoing },
];

/** "Vou / Talvez / Não vou": a escolhida fica marcada, inclusive enquanto a API ainda grava. */
export function Rsvp({
	title,
	current,
	disabled,
	onAnswer,
}: {
	title: string;
	current: RsvpChoice | null | undefined;
	disabled: boolean;
	onAnswer: (answer: RsvpChoice) => void;
}) {
	return (
		<View
			accessibilityRole="radiogroup"
			accessibilityLabel={`${texts.youGoing} ${title}`}
			style={styles.row}
		>
			{OPTIONS.map((option) => {
				const selected = current === option.value;
				return (
					<Pressable
						key={option.value}
						accessibilityRole="radio"
						accessibilityState={{ selected, disabled }}
						disabled={disabled}
						onPress={() => onAnswer(option.value)}
						style={({ pressed }) => [
							styles.option,
							selected && styles.selected,
							(pressed || disabled) && !selected && styles.dim,
						]}
					>
						<Text style={[styles.label, selected && styles.selectedLabel]}>
							{option.label()}
							{selected ? " ✓" : ""}
						</Text>
					</Pressable>
				);
			})}
		</View>
	);
}

const styles = StyleSheet.create({
	row: { flexDirection: "row", gap: 8 },
	option: {
		flex: 1,
		alignItems: "center",
		justifyContent: "center",
		minHeight: 48,
		paddingHorizontal: 8,
		borderRadius: 999,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	selected: { backgroundColor: colors.amber, borderColor: colors.amber },
	dim: { opacity: 0.6 },
	label: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 14 },
	selectedLabel: { color: colors.ink },
});
