import { colors } from "@galo/tokens";
import { StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../lib/texts";

/** Versão do app abaixo do mínimo da API: não dá para usar até atualizar. */
export function UpdateRequired() {
	return (
		<SafeAreaView style={styles.screen}>
			<View style={styles.content}>
				<Text style={styles.title} accessibilityRole="header">
					{texts.updateTitle}
				</Text>
				<Text style={styles.text}>{texts.updateBody}</Text>
			</View>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { flex: 1, justifyContent: "center", gap: 16, padding: 24 },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 30,
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 16,
		lineHeight: 24,
	},
});
