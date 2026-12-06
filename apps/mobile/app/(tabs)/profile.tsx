import { colors } from "@galo/tokens";
import { StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { useMe, useSignOut } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { Button } from "../../src/ui/Button";

/** Perfil: quem está no aparelho e como sair (sem sessão, a barra manda de volta ao início). O resto (telefone, exclusão da conta) chega nas próximas telas. */
export default function Profile() {
	const me = useMe();
	const signOut = useSignOut();

	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<View style={styles.content}>
				<Text style={styles.eyebrow}>{texts.profile}</Text>
				<Text style={styles.name}>{me.data?.displayName}</Text>
				<Text style={styles.text}>{me.data?.email}</Text>
				<Text style={[styles.text, styles.online]}>{texts.member}</Text>
			</View>
			<Button
				variant="link"
				label={texts.signOut}
				busy={signOut.isPending}
				onPress={() => signOut.mutate()}
			/>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, padding: 24, backgroundColor: colors.bg },
	content: { flex: 1, gap: 8 },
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
});
