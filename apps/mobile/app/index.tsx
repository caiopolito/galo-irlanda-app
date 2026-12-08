import { errorMessage, formatTime } from "@galo/shared";
import { colors } from "@galo/tokens";
import { Redirect, router } from "expo-router";
import { useEffect, useState } from "react";
import {
	ActivityIndicator,
	Image,
	Platform,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { API_URL, isProductionApi } from "../src/lib/config";
import { useMe, useSignOut } from "../src/lib/me";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { LegalLinks } from "../src/ui/LegalLinks";

/** Início: a marca, os dois relógios e a conta de quem está no aparelho. */
export default function Home() {
	const me = useMe();
	const [now, setNow] = useState(() => new Date());
	useEffect(() => {
		const timer = setInterval(() => setNow(new Date()), 10_000);
		return () => clearInterval(timer);
	}, []);

	// Sócio vai direto para a barra de baixo (Jogos · Votações · Início · Loja · Mais).
	if (me.data?.roles.includes("member")) return <Redirect href="/card" />;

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
				<Account />
				<Button
					variant="link"
					label={texts.shop}
					onPress={() => router.push("/shop")}
				/>
			</View>
			{/* Para não confundir qual banco está respondendo. */}
			{!isProductionApi && <Text style={styles.legal}>API: {API_URL}</Text>}
			<LegalLinks />
			<Text style={styles.legal}>{texts.legal}</Text>
		</SafeAreaView>
	);
}

function Account() {
	const me = useMe();
	const signOut = useSignOut();

	if (me.isPending) return <ActivityIndicator color={colors.amber} />;
	// Com a cópia guardada, falta de rede não esconde a conta nem a carteirinha.
	if (me.data === undefined)
		return (
			<View style={styles.account}>
				<Text style={styles.status}>{errorMessage(me.error)}</Text>
				<Button label={texts.retry} onPress={() => me.refetch()} />
			</View>
		);
	if (!me.data)
		return (
			<View style={styles.account}>
				<Button label={texts.signIn} onPress={() => router.push("/sign-in")} />
			</View>
		);

	const member = me.data.roles.includes("member");
	return (
		<View style={styles.account}>
			<Text style={styles.hello}>{texts.hello(me.data.displayName)}</Text>
			<Text style={[styles.status, member && styles.online]}>
				{member ? texts.member : texts.notMemberLead}
			</Text>
			{member && (
				<Button label={texts.myCard} onPress={() => router.push("/card")} />
			)}
			{/* A assinatura pelo app é da Apple (ADR 0044), só no iPhone. */}
			{!member && Platform.OS === "ios" && (
				<Button label={texts.joinTitle} onPress={() => router.push("/join")} />
			)}
			{/* Sócio acha os pedidos na aba "Mais"; quem não é, aqui. */}
			{!member && (
				<Button
					variant="link"
					label={texts.myOrders}
					onPress={() => router.push("/orders")}
				/>
			)}
			{/* Conta sem sócio também edita os dados e pode excluir a conta (Apple 5.1.1(v)). */}
			<Button
				variant="link"
				label={texts.myData}
				onPress={() => router.push("/account")}
			/>
			<Button
				variant="link"
				label={texts.signOut}
				busy={signOut.isPending}
				onPress={() => signOut.mutate()}
			/>
		</View>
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
	account: { alignSelf: "stretch", alignItems: "center", gap: 12 },
	hello: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 24,
	},
	legal: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 12,
		textAlign: "center",
	},
});
