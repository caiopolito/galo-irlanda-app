import { colors } from "@galo/tokens";
import { router } from "expo-router";
import type { ReactNode } from "react";
import { ScrollView, StyleSheet, Text } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../lib/texts";
import { Button } from "./Button";

/** Tela de leitura fora da barra de baixo (benefícios, fotos, documentos): título e "Voltar". */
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
				<Text style={styles.title} accessibilityRole="header">
					{title}
				</Text>
				{children}
				<Button
					variant="link"
					label={texts.back}
					onPress={() => router.back()}
				/>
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
