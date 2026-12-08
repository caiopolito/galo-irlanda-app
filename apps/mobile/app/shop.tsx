import { colors } from "@galo/tokens";
import { StyleSheet, Text } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../src/lib/texts";
import { BackButton } from "../src/ui/BackButton";
import { Shop } from "../src/ui/Shop";

/** A loja para quem não tem a barra de baixo: ver é aberto, comprar pede conta (ADR 0043). */
export default function PublicShop() {
	return (
		<SafeAreaView style={styles.screen}>
			<Shop
				header={
					<>
						<BackButton />
						<Text style={styles.title} accessibilityRole="header">
							{texts.shop}
						</Text>
					</>
				}
			/>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 30,
	},
});
