import { formatTime, unwrap, useApi } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useQuery } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { Image, Pressable, StyleSheet, Text, View } from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { texts } from "../src/lib/texts";

/** Primeira tela do esqueleto: prova que marca, pacotes compartilhados e API funcionam no aparelho. */
export default function Home() {
	const api = useApi();
	const health = useQuery({
		queryKey: ["health"],
		queryFn: () => unwrap(api.GET("/health")),
		retry: 1,
	});
	const [now, setNow] = useState(() => new Date());
	useEffect(() => {
		const timer = setInterval(() => setNow(new Date()), 10_000);
		return () => clearInterval(timer);
	}, []);

	const status = health.isPending
		? texts.checking
		: health.isError
			? texts.offline
			: texts.online;

	return (
		<SafeAreaView style={styles.screen}>
			<View style={styles.content}>
				<Image
					source={require("../assets/logo.png")}
					style={styles.logo}
					accessibilityLabel="Galo Irlanda"
				/>
				<Text style={styles.title}>{texts.tagline}</Text>
				{/* Horário sempre duplo (ADR 0009). */}
				<View style={styles.clocks}>
					<Clock label={texts.dublin} time={formatTime(now, "dublin")} />
					<Clock label={texts.bh} time={formatTime(now, "bh")} />
				</View>
				<Text style={[styles.status, health.isSuccess && styles.online]}>
					{status}
				</Text>
				{health.isError && (
					<Pressable
						accessibilityRole="button"
						style={styles.button}
						onPress={() => health.refetch()}
					>
						<Text style={styles.buttonText}>{texts.retry}</Text>
					</Pressable>
				)}
			</View>
			<Text style={styles.legal}>{texts.legal}</Text>
		</SafeAreaView>
	);
}

function Clock({ label, time }: { label: string; time: string }) {
	return (
		<View style={styles.clock}>
			<Text style={styles.time}>{time}</Text>
			<Text style={styles.zone}>{label}</Text>
		</View>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, padding: 24, backgroundColor: colors.bg },
	content: {
		flex: 1,
		alignItems: "center",
		justifyContent: "center",
		gap: 24,
	},
	logo: { width: 112, height: 112, borderRadius: 56 },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 34,
		textAlign: "center",
	},
	clocks: { flexDirection: "row", gap: 16 },
	clock: {
		alignItems: "center",
		minWidth: 128,
		padding: 16,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	time: {
		color: colors.amber,
		fontFamily: "Figtree_700Bold",
		fontSize: 30,
		fontVariant: ["tabular-nums"],
	},
	zone: { color: colors.muted, fontFamily: "Figtree_400Regular" },
	status: { color: colors.muted, fontFamily: "Figtree_400Regular" },
	online: { color: colors.green },
	button: {
		justifyContent: "center",
		minHeight: 48,
		paddingHorizontal: 24,
		borderRadius: 999,
		backgroundColor: colors.amber,
	},
	buttonText: { color: colors.ink, fontFamily: "Figtree_700Bold" },
	legal: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 12,
		textAlign: "center",
	},
});
