import { colors } from "@galo/tokens";
import { StyleSheet, Text } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../../src/lib/texts";
import { Shop } from "../../src/ui/Shop";

/** A loja na barra de baixo do sócio. */
export default function Store() {
	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<Shop
				header={
					<Text style={styles.title} accessibilityRole="header">
						{texts.shop}
					</Text>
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
