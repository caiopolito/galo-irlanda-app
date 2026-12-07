import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { useMe, useSignOut } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { Button } from "../../src/ui/Button";
import { LegalLinks } from "../../src/ui/LegalLinks";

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
			{/* Telas de leitura que não cabem na barra de baixo. */}
			<View style={styles.menu}>
				<MenuRow label={texts.myData} href="/account" />
				<MenuRow label={texts.benefits} href="/benefits" />
				<MenuRow label={texts.photos} href="/photos" />
				<MenuRow label={texts.documents} href="/documents" />
			</View>
			<LegalLinks />
			<Button
				variant="link"
				label={texts.signOut}
				busy={signOut.isPending}
				onPress={() => signOut.mutate()}
			/>
		</SafeAreaView>
	);
}

function MenuRow({
	label,
	href,
}: {
	label: string;
	href: "/account" | "/benefits" | "/photos" | "/documents";
}) {
	return (
		<Pressable
			accessibilityRole="link"
			onPress={() => router.push(href)}
			style={({ pressed }) => [styles.row, pressed && styles.dim]}
		>
			<Text style={styles.rowLabel}>{label}</Text>
			<Text style={styles.chevron} accessibilityElementsHidden>
				›
			</Text>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	row: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "space-between",
		minHeight: 56,
		paddingHorizontal: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	dim: { opacity: 0.6 },
	rowLabel: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 16 },
	chevron: { color: colors.amber, fontSize: 24 },
	screen: { flex: 1, padding: 24, backgroundColor: colors.bg },
	content: { gap: 8 },
	menu: { flex: 1, gap: 10, marginTop: 24 },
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
