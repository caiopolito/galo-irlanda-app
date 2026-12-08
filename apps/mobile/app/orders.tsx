import type { Schemas } from "@galo/api-client";
import {
	errorMessage,
	formatDayMonth,
	formatMoney,
	useMyOrders,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { router, useLocalSearchParams } from "expo-router";
import { useEffect, useState } from "react";
import { ActivityIndicator, StyleSheet, Text, View } from "react-native";
import { useMe } from "../src/lib/me";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

type Order = Schemas["ListMyOrdersItem"];

/** Meus pedidos. Quem acabou de pagar chega com `?order=` e espera o webhook confirmar. */
export default function Orders() {
	const me = useMe();
	const { order: justPaid } = useLocalSearchParams<{ order?: string }>();
	const orders = useMyOrders(!!me.data, justPaid);
	const confirming = !!justPaid && !orders.data?.some((o) => o.id === justPaid);
	// A confirmação costuma levar segundos. Passou disso, a tela diz o que fazer em vez de só esperar.
	const [slow, setSlow] = useState(false);
	useEffect(() => {
		if (!confirming) return;
		const timer = setTimeout(() => setSlow(true), 30_000);
		return () => clearTimeout(timer);
	}, [confirming]);

	return (
		<Page title={texts.myOrders}>
			{!me.data ? (
				<Button label={texts.signIn} onPress={() => router.push("/sign-in")} />
			) : orders.data ? (
				<>
					{confirming && (
						<Text style={styles.notice}>
							{slow ? texts.confirmingSlow : texts.confirmingPayment}
						</Text>
					)}
					{justPaid && !confirming && (
						<Text style={styles.ok}>{texts.paidThanks}</Text>
					)}
					{orders.data.length === 0 && !confirming && (
						<Text style={styles.text}>{texts.noOrders}</Text>
					)}
					{orders.data.map((order) => (
						<OrderCard key={order.id} order={order} />
					))}
				</>
			) : orders.isPending ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					<Text style={styles.text}>{errorMessage(orders.error)}</Text>
					<Button label={texts.retry} onPress={() => orders.refetch()} />
				</>
			)}
		</Page>
	);
}

function OrderCard({ order }: { order: Order }) {
	return (
		<View style={styles.card}>
			<Text style={styles.title}>
				{texts.orderNumber(
					order.number,
					formatDayMonth(new Date(order.createdAt), "dublin"),
				)}
			</Text>
			<Text style={styles.ok}>{texts.orderStatus[order.status]}</Text>
			{order.items.map((item) => (
				<Text
					key={`${item.productName}-${item.variantLabel}`}
					style={styles.text}
				>
					{item.quantity} × {item.productName} ({item.variantLabel})
				</Text>
			))}
			<Text style={styles.muted}>
				{order.delivery === "post" ? texts.byPost : texts.pickup} ·{" "}
				{formatMoney(order.totalCents)}
			</Text>
		</View>
	);
}

const styles = StyleSheet.create({
	card: {
		gap: 6,
		padding: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	title: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 16 },
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	muted: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 13,
	},
	ok: { color: colors.green, fontFamily: "Figtree_700Bold" },
	notice: { color: colors.amber, fontFamily: "Figtree_700Bold" },
});
