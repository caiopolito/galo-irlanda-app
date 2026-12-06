import { colors } from "@galo/tokens";
import { StyleSheet, Switch, Text, View } from "react-native";

/** Opção ligada/desligada com o texto ao lado (o texto também é o rótulo para o VoiceOver). */
export function Toggle({
	label,
	value,
	onChange,
}: {
	label: string;
	value: boolean;
	onChange: (value: boolean) => void;
}) {
	return (
		<View style={styles.row}>
			<Text style={styles.label}>{label}</Text>
			<Switch
				accessibilityLabel={label}
				value={value}
				onValueChange={onChange}
				trackColor={{ false: colors.lineStrong, true: colors.amber }}
				thumbColor={colors.text}
			/>
		</View>
	);
}

const styles = StyleSheet.create({
	row: { flexDirection: "row", alignItems: "center", gap: 16, minHeight: 48 },
	label: {
		flex: 1,
		color: colors.text,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
});
