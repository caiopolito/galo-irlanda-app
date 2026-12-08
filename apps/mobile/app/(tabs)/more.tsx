import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { openBrowserAsync } from "expo-web-browser";
import { Linking, ScrollView, StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { SUBSCRIPTIONS_URL, useAppleMembership } from "../../src/lib/iap";
import { useMe, useSignOut } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { Button } from "../../src/ui/Button";
import { MenuRow } from "../../src/ui/MenuRow";

/** Mais: quem está no aparelho, as telas que não cabem na barra, privacidade, contato e sair. */
export default function More() {
	const me = useMe();
	const signOut = useSignOut();
	const apple = useAppleMembership().data;

	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<ScrollView contentContainerStyle={styles.content}>
				<Text style={styles.eyebrow}>{texts.profile}</Text>
				<Text style={styles.name} accessibilityRole="header">
					{me.data?.displayName}
				</Text>
				<Text style={styles.text}>{me.data?.email}</Text>
				<Text style={[styles.text, styles.online]}>{texts.member}</Text>
				<View style={styles.menu}>
					<MenuRow
						label={texts.myData}
						onPress={() => router.push("/account")}
					/>
					{/* Mensalidade parada: dá para voltar por aqui. */}
					{apple && !apple.blocker && (
						<MenuRow
							label={texts.renewMembership}
							onPress={() => router.push("/join")}
						/>
					)}
					{apple?.managedByApple && (
						<MenuRow
							label={texts.manageSubscription}
							onPress={() => void Linking.openURL(SUBSCRIPTIONS_URL)}
						/>
					)}
					<MenuRow
						label={texts.myOrders}
						onPress={() => router.push("/orders")}
					/>
					<MenuRow
						label={texts.benefits}
						onPress={() => router.push("/benefits")}
					/>
					<MenuRow
						label={texts.photos}
						onPress={() => router.push("/photos")}
					/>
					<MenuRow
						label={texts.documents}
						onPress={() => router.push("/documents")}
					/>
					<MenuRow
						label={texts.privacy}
						onPress={() => void openBrowserAsync(texts.privacyUrl)}
					/>
					<MenuRow
						label={texts.contactUs}
						onPress={() => router.push("/contact")}
					/>
				</View>
				<Button
					variant="link"
					label={texts.signOut}
					busy={signOut.isPending}
					onPress={() => signOut.mutate()}
				/>
				<Text style={styles.legal}>{texts.legal}</Text>
			</ScrollView>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { padding: 24, gap: 8 },
	eyebrow: {
		color: colors.muted,
		fontFamily: "Figtree_700Bold",
		fontSize: 12,
		letterSpacing: 1,
		textTransform: "uppercase",
	},
	name: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 30,
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	online: { color: colors.green },
	menu: { gap: 10, marginVertical: 16 },
	legal: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 12,
		textAlign: "center",
	},
});
