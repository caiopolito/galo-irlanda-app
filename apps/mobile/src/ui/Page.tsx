import { colors } from "@galo/tokens";
import type { ReactNode } from "react";
import { ScrollView, StyleSheet, Text } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { BackButton } from "./BackButton";

/** Tela de leitura fora da barra de baixo (benefícios, fotos, documentos): seta de voltar e título. */
export function Page({
	title,
	children,
}: {
	title: string;
	children: ReactNode;
}) {
	return (
		<SafeAreaView style={styles.screen}>
			<ScrollView contentContainerStyle={styles.content}>
				<BackButton />
				<Text style={styles.title} accessibilityRole="header">
					{title}
				</Text>
				{children}
			</ScrollView>
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { padding: 20, gap: 16 },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 28,
	},
});
