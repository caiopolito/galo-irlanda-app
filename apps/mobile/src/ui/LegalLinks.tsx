import { router } from "expo-router";
import { openBrowserAsync } from "expo-web-browser";
import { StyleSheet, View } from "react-native";
import { texts } from "../lib/texts";
import { Button } from "./Button";

/**
 * Privacidade e contato para quem não tem a barra de baixo (sem sessão ou sem ser sócio): a Apple exige os
 * dois (5.1.1(i) e 1.5). O sócio acha na aba "Mais".
 */
export function LegalLinks() {
	return (
		<View style={styles.links}>
			<Button
				variant="link"
				label={texts.privacy}
				onPress={() => void openBrowserAsync(texts.privacyUrl)}
			/>
			<Button
				variant="link"
				label={texts.contactUs}
				onPress={() => router.push("/contact")}
			/>
		</View>
	);
}

const styles = StyleSheet.create({
	links: {
		flexDirection: "row",
		flexWrap: "wrap",
		justifyContent: "center",
		columnGap: 24,
	},
});
