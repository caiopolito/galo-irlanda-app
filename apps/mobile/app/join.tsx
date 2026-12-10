import { errorMessage, unwrap, useApi } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useQueryClient } from "@tanstack/react-query";
import { router } from "expo-router";
import { openBrowserAsync } from "expo-web-browser";
import { useCallback, useEffect, useState } from "react";
import { ActivityIndicator, StyleSheet, Text, View } from "react-native";
import { loadStore, TERMS_URL, useAppleMembership } from "../src/lib/iap";
import { meKey, useMe } from "../src/lib/me";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

type Plan = { id: string; price: string };

/**
 * Virar sócio pelo iPhone (ADR 0044): só os planos sem kit, cobrados pela Apple. A tela mostra o que a Apple
 * exige (preço, período, renovação, termos, privacidade e restaurar compras).
 */
export default function Join() {
	const api = useApi();
	const queryClient = useQueryClient();
	const me = useMe();
	const offer = useAppleMembership(!!me.data);
	const [plans, setPlans] = useState<Plan[] | null>(null);
	const [unavailable, setUnavailable] = useState(false);
	const [busy, setBusy] = useState<string | null>(null);
	const [message, setMessage] = useState<string | null>(null);
	const productIds = offer.data?.productIds;

	/** A API confere a assinatura da Apple; só depois a transação é dada por encerrada. */
	const deliver = useCallback(
		async (purchase: import("expo-iap").Purchase) => {
			const store = loadStore();
			if (!store || !purchase.purchaseToken) return;
			try {
				await unwrap(
					api.POST("/api/account/membership/apple", {
						body: { signedTransaction: purchase.purchaseToken },
					}),
				);
				await store.finishTransaction({ purchase, isConsumable: false });
				await queryClient.invalidateQueries({ queryKey: ["account"] });
				await queryClient.invalidateQueries({ queryKey: ["member"] });
				// A barra de baixo só abre quando a conta já aparece como sócia.
				await queryClient.refetchQueries({ queryKey: meKey });
				router.dismissAll();
				router.replace("/card");
			} catch (error) {
				// A transação continua aberta: volta a ser entregue na próxima visita a esta tela.
				setMessage(errorMessage(error));
				setBusy(null);
			}
		},
		[api, queryClient],
	);

	useEffect(() => {
		if (!productIds) return;
		const store = loadStore();
		if (!store) return setUnavailable(true);

		let active = true;
		let listeners: { remove: () => void }[];
		try {
			listeners = [
				store.purchaseUpdatedListener(deliver),
				store.purchaseErrorListener((error) => {
					setBusy(null);
					if (error.code !== store.ErrorCode.UserCancelled)
						setMessage(texts.purchaseFailed);
				}),
			];
		} catch {
			// Build feito antes do pacote entrar: o código nativo não está lá.
			return setUnavailable(true);
		}
		(async () => {
			await store.initConnection();
			const products =
				(await store.fetchProducts({ skus: [...productIds], type: "subs" })) ??
				[];
			if (!active) return;
			// Na ordem da API: mensal e anual.
			setPlans(
				productIds.flatMap((id) => {
					const product = products.find((p) => p.id === id);
					return product ? [{ id, price: product.displayPrice }] : [];
				}),
			);
		})().catch(() => active && setUnavailable(true));

		return () => {
			active = false;
			for (const listener of listeners) listener.remove();
			void store.endConnection();
		};
	}, [productIds, deliver]);

	const buy = async (sku: string) => {
		const store = loadStore();
		if (!store || !offer.data) return;
		setMessage(null);
		setBusy(sku);
		try {
			// A resposta chega pelos ouvintes acima.
			await store.requestPurchase({
				type: "subs",
				request: {
					apple: { sku, appAccountToken: offer.data.accountToken },
				},
			});
		} catch {
			setBusy(null);
		}
	};

	const restore = async () => {
		const store = loadStore();
		if (!store || !productIds) return;
		setMessage(null);
		setBusy("restore");
		try {
			await store.restorePurchases();
			const purchase = (await store.getAvailablePurchases()).find((p) =>
				productIds.includes(p.productId),
			);
			if (purchase) return await deliver(purchase);
			setMessage(texts.nothingToRestore);
		} catch {
			setMessage(texts.purchaseFailed);
		}
		setBusy(null);
	};

	return (
		<Page title={texts.joinTitle}>
			<Text style={styles.text}>{texts.joinLead}</Text>
			{texts.joinPerks.map((perk) => (
				<Text key={perk} style={styles.text}>
					· {perk}
				</Text>
			))}

			{!me.data ? (
				<Button label={texts.signIn} onPress={() => router.push("/sign-in")} />
			) : offer.isError ? (
				<>
					<Text style={styles.warning}>{errorMessage(offer.error)}</Text>
					<Button label={texts.retry} onPress={() => offer.refetch()} />
				</>
			) : offer.data?.blocker ? (
				<Text style={styles.warning}>{offer.data.blocker}</Text>
			) : unavailable || plans?.length === 0 ? (
				<Text style={styles.warning}>{texts.storeUnavailable}</Text>
			) : !plans || !productIds ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					{plans.map((plan) => {
						const yearly = plan.id === productIds[1];
						return (
							<View key={plan.id} style={styles.card}>
								<Text style={styles.plan}>
									{yearly ? texts.planYearly : texts.planMonthly}
								</Text>
								<Text style={styles.price}>
									{yearly
										? texts.perYear(plan.price)
										: texts.perMonth(plan.price)}
								</Text>
								<Button
									label={texts.subscribe}
									busy={busy === plan.id}
									disabled={busy !== null && busy !== plan.id}
									onPress={() => buy(plan.id)}
								/>
							</View>
						);
					})}
					<Button
						variant="link"
						label={texts.restorePurchases}
						busy={busy === "restore"}
						onPress={restore}
					/>
				</>
			)}

			{message && (
				<Text style={styles.warning} accessibilityRole="alert">
					{message}
				</Text>
			)}
			<Text style={styles.muted}>{texts.renewalNote}</Text>
			<Button
				variant="link"
				label={texts.terms}
				onPress={() => void openBrowserAsync(TERMS_URL)}
			/>
			<Button
				variant="link"
				label={texts.privacy}
				onPress={() => void openBrowserAsync(texts.privacyUrl)}
			/>
		</Page>
	);
}

const styles = StyleSheet.create({
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	muted: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 13,
		lineHeight: 19,
	},
	warning: { color: colors.amber, fontFamily: "Figtree_700Bold", fontSize: 14 },
	card: {
		gap: 8,
		padding: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	plan: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 22,
	},
	price: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 17,
		fontVariant: ["tabular-nums"],
	},
});
