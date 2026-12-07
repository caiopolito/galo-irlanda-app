import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { openBrowserAsync } from "expo-web-browser";
import { StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../../src/lib/texts";
import { MenuRow } from "../../src/ui/MenuRow";

/** Mais: privacidade e contato. */
export default function More() {
	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<Text style={styles.title} accessibilityRole="header">
				{texts.tabMore}
			</Text>
			<View style={styles.menu}>
				<MenuRow
					label={texts.privacy}
					onPress={() => void openBrowserAsync(texts.privacyUrl)}
				/>
				<MenuRow
					label={texts.contactUs}
					onPress={() => router.push("/contact")}
				/>
			</View>
			<Text style={styles.legal}>{texts.legal}</Text>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, padding: 24, backgroundColor: colors.bg },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 30,
	},
	menu: { flex: 1, gap: 10, marginTop: 24 },
	legal: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 12,
		textAlign: "center",
	},
});
