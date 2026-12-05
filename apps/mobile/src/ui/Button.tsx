import { colors } from "@galo/tokens";
import { ActivityIndicator, Pressable, StyleSheet, Text } from "react-native";

/** Botão em pílula do layout: âmbar para a ação principal, texto para o resto. */
export function Button({
	label,
	onPress,
	busy = false,
	disabled = false,
	variant = "primary",
}: {
	label: string;
	onPress: () => void;
	busy?: boolean;
	disabled?: boolean;
	variant?: "primary" | "link";
}) {
	const primary = variant === "primary";
	return (
		<Pressable
			accessibilityRole="button"
			accessibilityState={{ busy, disabled: disabled || busy }}
			disabled={disabled || busy}
			onPress={onPress}
			style={({ pressed }) => [
				styles.base,
				primary && styles.primary,
				(pressed || disabled) && styles.dim,
			]}
		>
			{busy ? (
				<ActivityIndicator color={primary ? colors.ink : colors.amber} />
			) : (
				<Text style={primary ? styles.primaryText : styles.linkText}>
					{label}
				</Text>
			)}
		</Pressable>
	);
}

const styles = StyleSheet.create({
	base: {
		alignItems: "center",
		justifyContent: "center",
		alignSelf: "stretch",
		minHeight: 52,
		paddingHorizontal: 24,
		borderRadius: 999,
	},
	primary: { backgroundColor: colors.amber },
	dim: { opacity: 0.6 },
	primaryText: {
		color: colors.ink,
		fontFamily: "Figtree_700Bold",
		fontSize: 16,
	},
	linkText: {
		color: colors.text,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
		textDecorationLine: "underline",
	},
});
