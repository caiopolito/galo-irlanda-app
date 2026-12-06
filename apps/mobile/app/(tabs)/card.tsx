import {
	errorMessage,
	intlLocale,
	unwrap,
	useApi,
	useMemberProfile,
} from "@galo/shared";
import { colors, radius } from "@galo/tokens";
import { useState } from "react";
import {
	ActivityIndicator,
	Image,
	Linking,
	ScrollView,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import Svg, { Line, SvgXml } from "react-native-svg";
import { useMemberCard } from "../../src/lib/card";
import { API_URL } from "../../src/lib/config";
import { useMe } from "../../src/lib/me";
import { texts } from "../../src/lib/texts";
import { Button } from "../../src/ui/Button";

/** Carteirinha em cartão de embarque, com o mesmo QR do site. Abre sem rede pela cópia guardada. */
export default function Card() {
	const card = useMemberCard();

	return (
		<SafeAreaView style={styles.screen} edges={["top"]}>
			<ScrollView contentContainerStyle={styles.content}>
				<Greeting />
				{card.data ? (
					<>
						<BoardingPass card={card.data} />
						{/* O passe vem da API: sem rede (cópia guardada), o botão some. */}
						{card.data.appleWallet && !card.isError && <AppleWalletButton />}
						{card.isError && (
							<Text style={styles.note}>
								{texts.savedCopy(formatDate(card.dataUpdatedAt))}
							</Text>
						)}
					</>
				) : card.isPending ? (
					<ActivityIndicator color={colors.amber} />
				) : (
					<>
						<Text style={styles.note}>
							{card.isError ? errorMessage(card.error) : texts.noCard}
						</Text>
						{card.isError && (
							<Button label={texts.retry} onPress={() => card.refetch()} />
						)}
					</>
				)}
			</ScrollView>
		</SafeAreaView>
	);
}

/**
 * "Adicionar à Apple Wallet" (ADR 0037): a API devolve um link de uso curto e o Safari abre o passe com o
 * botão "Adicionar", como no site. Baixar o arquivo e compartilhar só oferece "Salvar em Arquivos".
 */
function AppleWalletButton() {
	const api = useApi();
	const [busy, setBusy] = useState(false);
	const [failed, setFailed] = useState(false);
	const add = async () => {
		setBusy(true);
		setFailed(false);
		try {
			const { url } = await unwrap(
				api.GET("/api/member/card/apple-wallet/link"),
			);
			// O endereço vem com o domínio público da API; o app usa o dele (a API local no desenvolvimento).
			const link = new URL(url);
			await Linking.openURL(`${API_URL}${link.pathname}${link.search}`);
		} catch {
			setFailed(true);
		} finally {
			setBusy(false);
		}
	};
	return (
		<>
			<Button
				label={texts.addAppleWallet}
				busy={busy}
				onPress={() => void add()}
			/>
			{failed && <Text style={styles.note}>{texts.walletFailed}</Text>}
		</>
	);
}

/** Bom dia / boa tarde / boa noite pela hora de Dublin, onde a Massa está. */
function salutation(now: Date) {
	const hour = Number(
		new Intl.DateTimeFormat("en-GB", {
			timeZone: "Europe/Dublin",
			hour: "2-digit",
			hourCycle: "h23",
		}).format(now),
	);
	if (hour >= 5 && hour < 12) return texts.morning;
	if (hour >= 12 && hour < 18) return texts.afternoon;
	return texts.evening;
}

/** O nome vem da cópia guardada (abre sem rede); o resto só aparece quando o painel responde. */
function Greeting() {
	const me = useMe();
	const profile = useMemberProfile();
	const dashboard = profile.data;
	const since = dashboard
		? new Intl.DateTimeFormat(intlLocale(), {
				month: "short",
				year: "numeric",
				timeZone: "Europe/Dublin",
			})
				.format(new Date(dashboard.joinedAt))
				.replace(".", "")
		: null;

	return (
		<View style={styles.greeting}>
			<Text style={styles.hand}>{texts.greetingNote}</Text>
			<Text style={styles.hello}>
				{salutation(new Date())}, {me.data?.displayName}.
			</Text>
			{dashboard && since && (
				<>
					<Text style={styles.note}>
						{texts.since(
							String(dashboard.memberNumber).padStart(4, "0"),
							since,
						)}
					</Text>
					<Text style={styles.note}>
						{dashboard.membership.isActive ? texts.feeOk : texts.feePending}
						{" · "}
						{texts.attended(dashboard.attended)}
					</Text>
				</>
			)}
		</View>
	);
}

const formatDate = (value: string | number) =>
	new Date(value).toLocaleDateString(intlLocale(), {
		day: "2-digit",
		month: "2-digit",
		year: "numeric",
		timeZone: "Europe/Dublin",
	});

function BoardingPass({
	card,
}: {
	card: NonNullable<ReturnType<typeof useMemberCard>["data"]>;
}) {
	const validUntil = card.validUntil ? formatDate(card.validUntil) : "—";
	return (
		<View style={styles.pass}>
			{/* Faixa tricolor: verde / papel / âmbar. */}
			<View style={styles.band}>
				<View style={[styles.stripe, { backgroundColor: colors.green }]} />
				<View style={[styles.stripe, { backgroundColor: colors.paper }]} />
				<View style={[styles.stripe, { backgroundColor: colors.amber }]} />
			</View>
			<View style={styles.main}>
				<View style={styles.top}>
					<Image
						source={require("../../assets/logo.png")}
						style={styles.logo}
					/>
					<Text style={styles.heading}>{texts.boardingPass}</Text>
					<Text style={card.isActive ? styles.chip : styles.season}>
						{card.isActive
							? texts.activeChip
							: texts.season(new Date().getFullYear())}
					</Text>
				</View>
				<View style={styles.route}>
					<Text style={[styles.airport, styles.dub]}>DUB</Text>
					<Text style={styles.plane}>{"✈\uFE0E"}</Text>
					<Text style={styles.airport}>CNF</Text>
				</View>
				<View style={styles.fields}>
					<Field label={texts.passenger} value={card.fullName} wide />
					<Field
						label={texts.number}
						value={String(card.memberNumber).padStart(4, "0")}
					/>
					<Field
						label={texts.validUntil}
						value={card.isActive ? validUntil : texts.pending}
					/>
					{card.interval && (
						<Field
							label={texts.plan}
							value={card.interval === "year" ? texts.yearly : texts.monthly}
						/>
					)}
				</View>
			</View>
			{/* Picote do cartão de embarque. */}
			<Svg width="100%" height={2}>
				<Line
					x1="0"
					y1="1"
					x2="100%"
					y2="1"
					stroke={colors.paperLine}
					strokeWidth={2}
					strokeDasharray="6 5"
				/>
			</Svg>
			<View style={styles.stub}>
				<View
					accessible
					accessibilityRole="image"
					accessibilityLabel={texts.qr}
				>
					<SvgXml xml={card.qrSvg} width={220} height={220} />
				</View>
				<Text style={styles.show}>{texts.showAtPub}</Text>
			</View>
		</View>
	);
}

function Field({
	label,
	value,
	wide = false,
}: {
	label: string;
	value: string;
	wide?: boolean;
}) {
	return (
		<View style={wide ? styles.wide : styles.field}>
			<Text style={styles.label}>{label}</Text>
			<Text style={styles.value}>{value}</Text>
		</View>
	);
}

const styles = StyleSheet.create({
	greeting: { alignSelf: "stretch", gap: 4 },
	hand: {
		color: colors.amber,
		fontFamily: "ReenieBeanie_400Regular",
		fontSize: 26,
		transform: [{ rotate: "-2deg" }],
		alignSelf: "flex-start",
	},
	hello: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 28,
	},
	screen: { flex: 1, backgroundColor: colors.bg },
	content: { flexGrow: 1, justifyContent: "center", gap: 16, padding: 20 },
	note: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		textAlign: "center",
		lineHeight: 22,
	},
	pass: {
		overflow: "hidden",
		borderRadius: radius.xl,
		backgroundColor: colors.paper,
	},
	band: { flexDirection: "row", height: 6 },
	stripe: { flex: 1 },
	main: { gap: 16, padding: 20 },
	top: { flexDirection: "row", alignItems: "center", gap: 10 },
	logo: { width: 34, height: 34, borderRadius: 17 },
	heading: {
		flex: 1,
		color: colors.ink,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 16,
	},
	chip: {
		overflow: "hidden",
		paddingHorizontal: 10,
		paddingVertical: 5,
		borderRadius: radius.pill,
		backgroundColor: colors.greenDeep,
		color: colors.paper,
		fontFamily: "Figtree_700Bold",
		fontSize: 11,
	},
	season: {
		color: colors.inkMuted,
		fontFamily: "Figtree_700Bold",
		fontSize: 11,
	},
	route: { flexDirection: "row", alignItems: "center", gap: 14 },
	airport: {
		color: colors.ink,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 40,
	},
	dub: { color: colors.greenDeep },
	plane: { color: colors.ink, fontSize: 22 },
	fields: { flexDirection: "row", flexWrap: "wrap", rowGap: 14 },
	wide: { width: "100%" },
	field: { flexGrow: 1, minWidth: 90 },
	label: {
		color: colors.inkMuted,
		fontFamily: "Figtree_400Regular",
		fontSize: 12,
	},
	value: {
		color: colors.ink,
		fontFamily: "Figtree_700Bold",
		fontSize: 17,
		fontVariant: ["tabular-nums"],
	},
	stub: { alignItems: "center", gap: 10, padding: 20 },
	show: {
		color: colors.inkMuted,
		fontFamily: "Figtree_400Regular",
		fontSize: 13,
		textAlign: "center",
	},
});
