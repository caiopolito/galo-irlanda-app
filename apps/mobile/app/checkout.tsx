import type { Schemas } from "@galo/api-client";
import {
	ApiError,
	errorMessage,
	formatMoney,
	fullEircode,
	shippingCents,
	shopKeys,
	unwrap,
	useAddressLookup,
	useApi,
	useShopCheckout,
	useShopProducts,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { useQueryClient } from "@tanstack/react-query";
import { router } from "expo-router";
import { dismissBrowser, openBrowserAsync } from "expo-web-browser";
import { useRef, useState } from "react";
import { Linking, Pressable, StyleSheet, Text, View } from "react-native";
import { cartLines, clearCart, useCart } from "../src/lib/cart";
import { useMe } from "../src/lib/me";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Field } from "../src/ui/Field";
import { Page } from "../src/ui/Page";

const emptyAddress = {
	eircode: "",
	name: "",
	line1: "",
	line2: "",
	town: "",
	county: "",
};

/**
 * Fechar o pedido: itens, retirada ou correio e o pagamento no Stripe, na folha de navegador (Apple Pay na
 * página deles). O total com desconto de sócio é calculado pela API.
 */
export default function Checkout() {
	const api = useApi();
	const queryClient = useQueryClient();
	const me = useMe();
	const shop = useShopProducts();
	const lines = cartLines(useCart(), shop.data);
	const [delivery, setDelivery] = useState<Schemas["DeliveryMethod"]>("pickup");
	const [address, setAddress] = useState(emptyAddress);
	const [unfinished, setUnfinished] = useState(false);
	const [paying, setPaying] = useState(false);
	const checkout = useShopCheckout();
	const lookup = useAddressLookup();
	// O último Eircode buscado: não repete a busca (que custa) e descarta resposta atrasada.
	const asked = useRef<string | null>(null);
	const error = checkout.error instanceof ApiError ? checkout.error : null;

	const rates = shop.data?.shippingRates ?? [];
	const shipping = shippingCents(
		rates,
		shop.data?.packagingGrams ?? 0,
		lines.map((l) => ({
			weightGrams: l.product.weightGrams,
			quantity: l.quantity,
		})),
	);
	// Pesado demais para o correio: fica a retirada, mesmo que o correio estivesse marcado.
	const posting = delivery === "post" && shipping !== null;
	const items = lines.reduce(
		(sum, l) => sum + l.variant.priceCents * l.quantity,
		0,
	);
	const total = items + (posting ? shipping : 0);
	const discounted = lines.some((l) => l.product.memberDiscountPercent > 0);

	const typeEircode = (value: string) => {
		setAddress((a) => ({ ...a, eircode: value }));
		const eircode = fullEircode(value);
		if (!me.data || !eircode || eircode === asked.current) return;
		asked.current = eircode;
		lookup.mutate(eircode, {
			onSuccess: (found) => {
				if (asked.current !== eircode) return;
				// O que veio entra; o que não veio fica como a pessoa deixou.
				setAddress((a) => ({
					...a,
					eircode,
					line1: found.line1 ?? a.line1,
					line2: found.line2 ?? a.line2,
					town: found.town ?? a.town,
					county: found.county ?? a.county,
				}));
			},
		});
	};

	const pay = async () => {
		setUnfinished(false);
		setPaying(true);
		let paid = false;
		// O Stripe volta com `galoirlanda://checkout-return`; ouvir o link é o que fecha o navegador.
		const returned = Linking.addEventListener("url", ({ url }) => {
			if (!url.includes("checkout-return")) return;
			paid = url.includes("paid=1");
			void dismissBrowser();
		});
		try {
			const order = await checkout.mutateAsync({
				items: lines.map((l) => ({
					variantId: l.variant.id,
					quantity: l.quantity,
				})),
				delivery: posting ? "post" : "pickup",
				address: posting ? address : null,
				client: "native",
			});
			await openBrowserAsync(order.checkoutUrl);
			// Fechou à mão depois de pagar: o pedido já pode estar lá.
			if (!paid)
				paid = await unwrap(api.GET("/api/account/shop/orders"))
					.then((orders) => orders.some((o) => o.id === order.orderId))
					.catch(() => false);
			// O estoque mudou.
			void queryClient.invalidateQueries({ queryKey: shopKeys.products });
			if (!paid) return setUnfinished(true);
			clearCart();
			// Fecha a sacola e o que veio antes: a seta dos pedidos volta para o começo.
			router.dismissAll();
			router.push({
				pathname: "/orders",
				params: { order: order.orderId },
			});
		} catch {
			// O erro aparece pela mutação.
		} finally {
			returned.remove();
			setPaying(false);
		}
	};

	if (lines.length === 0)
		return (
			<Page title={texts.checkout}>
				<Text style={styles.text}>{texts.cartEmpty}</Text>
			</Page>
		);

	return (
		<Page title={texts.checkout}>
			{lines.map((line) => (
				<View key={line.variant.id} style={styles.row}>
					<Text style={[styles.text, styles.grow]}>
						{line.quantity} × {line.product.name} ({line.variant.label})
					</Text>
					<Text style={styles.price}>
						{formatMoney(line.variant.priceCents * line.quantity)}
					</Text>
				</View>
			))}

			<View style={styles.choices}>
				<Choice
					label={texts.pickup}
					detail={texts.pickupDetail}
					on={!posting}
					onPress={() => setDelivery("pickup")}
				/>
				{shipping !== null && (
					<Choice
						label={texts.post(formatMoney(shipping))}
						detail={texts.postDetail}
						on={posting}
						onPress={() => setDelivery("post")}
					/>
				)}
				{shipping === null && rates.length > 0 && (
					<Text style={styles.muted}>{texts.tooHeavy}</Text>
				)}
			</View>

			{posting && (
				<>
					<Field
						label="Eircode"
						autoComplete="postal-code"
						autoCapitalize="characters"
						autoCorrect={false}
						value={address.eircode}
						onChangeText={typeEircode}
						hint={
							lookup.isPending
								? texts.addressSearching
								: lookup.isSuccess
									? // Muitas vezes a AWS só sabe a rua: o número a pessoa põe.
										/\d/.test(lookup.data.line1 ?? "")
										? texts.addressFound
										: texts.addressAddNumber
									: lookup.isError
										? texts.addressNotFound
										: texts.eircodeHint
						}
						error={error?.field("eircode")}
					/>
					{(
						[
							["name", texts.addressName, "name"],
							["line1", texts.addressLine1, "address-line1"],
							["line2", texts.addressLine2, "address-line2"],
							["town", texts.town, "postal-address-locality"],
							["county", texts.county, "postal-address-region"],
						] as const
					).map(([key, label, autoComplete]) => (
						<Field
							key={key}
							label={label}
							autoComplete={autoComplete}
							autoCapitalize="words"
							value={address[key]}
							onChangeText={(v) => setAddress((a) => ({ ...a, [key]: v }))}
							error={error?.field(key)}
						/>
					))}
				</>
			)}

			{posting && (
				<View style={styles.row}>
					<Text style={[styles.text, styles.grow]}>{texts.postage}</Text>
					<Text style={styles.price}>{formatMoney(shipping)}</Text>
				</View>
			)}
			<View style={styles.row}>
				<Text style={[styles.total, styles.grow]}>{texts.total}</Text>
				<Text style={styles.total}>{formatMoney(total)}</Text>
			</View>
			{discounted && <Text style={styles.muted}>{texts.discountNote}</Text>}
			<Text style={styles.muted}>{texts.payNote}</Text>

			{unfinished && <Text style={styles.warning}>{texts.unfinished}</Text>}
			{checkout.isError && (
				<Text style={styles.warning} accessibilityRole="alert">
					{error?.field("items") ??
						error?.field("delivery") ??
						(error?.problem.errors
							? texts.checkFields
							: errorMessage(checkout.error))}
				</Text>
			)}
			{me.data ? (
				<Button label={texts.pay} busy={paying} onPress={pay} />
			) : (
				<>
					<Text style={styles.text}>{texts.accountToBuy}</Text>
					<Button
						label={texts.signIn}
						onPress={() => router.push("/sign-in")}
					/>
				</>
			)}
		</Page>
	);
}

function Choice({
	label,
	detail,
	on,
	onPress,
}: {
	label: string;
	detail: string;
	on: boolean;
	onPress: () => void;
}) {
	return (
		<Pressable
			accessibilityRole="radio"
			accessibilityState={{ selected: on }}
			onPress={onPress}
			style={[styles.choice, on && styles.choiceOn]}
		>
			<Text style={styles.price}>{label}</Text>
			<Text style={styles.muted}>{detail}</Text>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	row: { flexDirection: "row", gap: 12 },
	grow: { flex: 1 },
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
	price: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 15,
		fontVariant: ["tabular-nums"],
	},
	total: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 22,
	},
	choices: { gap: 10 },
	choice: {
		gap: 4,
		minHeight: 56,
		padding: 16,
		borderRadius: 20,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	choiceOn: { borderColor: colors.amber, backgroundColor: colors.surface },
	warning: { color: colors.amber, fontFamily: "Figtree_700Bold", fontSize: 14 },
});
