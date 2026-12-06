import { colors } from "@galo/tokens";
import {
	StyleSheet,
	Text,
	TextInput,
	type TextInputProps,
	View,
} from "react-native";

/** Rótulo, campo de texto e o erro do servidor logo abaixo. */
export function Field({
	label,
	hint,
	error,
	...input
}: TextInputProps & { label: string; hint?: string; error?: string | null }) {
	return (
		<View style={styles.field}>
			<Text style={styles.label}>{label}</Text>
			<TextInput
				accessibilityLabel={label}
				placeholderTextColor={colors.faint}
				{...input}
				style={[styles.input, error ? styles.invalid : null]}
			/>
			{error ? (
				<Text style={styles.error} accessibilityRole="alert">
					{error}
				</Text>
			) : (
				hint && <Text style={styles.hint}>{hint}</Text>
			)}
		</View>
	);
}

const styles = StyleSheet.create({
	field: { gap: 6 },
	label: {
		color: colors.textSoft,
		fontFamily: "Figtree_700Bold",
		fontSize: 14,
	},
	input: {
		minHeight: 52,
		paddingHorizontal: 16,
		borderWidth: 1,
		borderColor: colors.lineStrong,
		borderRadius: 14,
		backgroundColor: colors.surface,
		color: colors.text,
		fontFamily: "Figtree_400Regular",
		fontSize: 17,
	},
	invalid: { borderColor: colors.amber },
	hint: { color: colors.muted, fontFamily: "Figtree_400Regular", fontSize: 13 },
	error: { color: colors.amber, fontFamily: "Figtree_700Bold", fontSize: 13 },
});
