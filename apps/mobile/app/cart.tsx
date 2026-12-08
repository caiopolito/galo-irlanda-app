import { formatMoney, useShopProducts } from "@galo/shared";
import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { cartLines, setQuantity, useCart } from "../src/lib/cart";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";
import { ProductPhoto } from "../src/ui/ProductPhoto";
import { QuantityStepper } from "../src/ui/QuantityStepper";

/** A sacola: mudar quantidades ou tirar itens antes de fechar o pedido. */
export default function Cart() {
	const shop = useShopProducts();
	const lines = cartLines(useCart(), shop.data);

	if (lines.length === 0)
		return (
			<Page title={texts.bag}>
				<Text style={styles.text}>{texts.cartEmpty}</Text>
			</Page>
		);

	const total = lines.reduce(
		(sum, l) => sum + l.variant.priceCents * l.quantity,
		0,
	);
	return (
		<Page title={texts.bag}>
			{lines.map(({ product, variant, quantity }) => {
				// Produto sem tamanhos não precisa repetir o nome da única opção.
				const name =
					product.variants.length > 1
						? `${product.name} (${variant.label})`
						: product.name;
				return (
					<View key={variant.id} style={styles.card}>
						<Pressable
							accessibilityRole="button"
							onPress={() =>
								router.push({
									pathname: "/product/[id]",
									params: { id: product.id },
								})
							}
							style={styles.item}
						>
							<View style={styles.photo}>
								<ProductPhoto
									url={product.photoUrl}
									name={product.name}
									width={480}
									caption={false}
								/>
							</View>
							<View style={styles.grow}>
								<Text style={styles.name}>{name}</Text>
								<Text style={styles.price}>
									{formatMoney(variant.priceCents * quantity)}
								</Text>
							</View>
						</Pressable>
						<View style={styles.actions}>
							<Pressable
								accessibilityRole="button"
								accessibilityLabel={texts.removeItem(name)}
								onPress={() => setQuantity(variant.id, 0)}
								style={styles.remove}
							>
								<Text style={styles.removeText}>{texts.remove}</Text>
							</Pressable>
							<QuantityStepper
								variantId={variant.id}
								name={name}
								quantity={quantity}
							/>
						</View>
					</View>
				);
			})}
			<View style={styles.item}>
				<Text style={[styles.total, styles.grow]}>{texts.total}</Text>
				<Text style={styles.total}>{formatMoney(total)}</Text>
			</View>
			<Button label={texts.checkout} onPress={() => router.push("/checkout")} />
		</Page>
	);
}

const styles = StyleSheet.create({
	card: {
		gap: 8,
		padding: 14,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	item: { flexDirection: "row", gap: 12 },
	photo: { width: 72 },
	grow: { flex: 1 },
	actions: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "space-between",
	},
	remove: { minHeight: 44, justifyContent: "center" },
	removeText: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
		textDecorationLine: "underline",
	},
	name: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 16 },
	price: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
		fontVariant: ["tabular-nums"],
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	total: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 22,
	},
});
