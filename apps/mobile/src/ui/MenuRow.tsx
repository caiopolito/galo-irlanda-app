import { colors } from "@galo/tokens";
import { Pressable, StyleSheet, Text } from "react-native";

/** Linha de menu que leva a outra tela. */
export function MenuRow({
	label,
	onPress,
}: {
	label: string;
	onPress: () => void;
}) {
	return (
		<Pressable
			accessibilityRole="link"
			onPress={onPress}
			style={({ pressed }) => [styles.row, pressed && styles.dim]}
		>
			<Text style={styles.label}>{label}</Text>
			<Text style={styles.chevron} accessibilityElementsHidden>
				›
			</Text>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	row: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "space-between",
		minHeight: 56,
		paddingHorizontal: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	dim: { opacity: 0.6 },
	label: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 16 },
	chevron: { color: colors.amber, fontSize: 24 },
});
