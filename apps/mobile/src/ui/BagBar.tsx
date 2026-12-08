import { formatMoney, useShopProducts } from "@galo/shared";
import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { StyleSheet, View } from "react-native";
import { cartLines, useCart } from "../lib/cart";
import { texts } from "../lib/texts";
import { Button } from "./Button";

/** O atalho para a sacola, preso embaixo enquanto há algo nela. */
export function BagBar() {
	const shop = useShopProducts();
	const lines = cartLines(useCart(), shop.data);
	if (lines.length === 0) return null;
	const count = lines.reduce((sum, l) => sum + l.quantity, 0);
	const total = lines.reduce(
		(sum, l) => sum + l.variant.priceCents * l.quantity,
		0,
	);
	return (
		<View style={styles.bar}>
			<Button
				label={texts.viewBag(count, formatMoney(total))}
				onPress={() => router.push("/cart")}
			/>
		</View>
	);
}

const styles = StyleSheet.create({
	bar: {
		paddingHorizontal: 20,
		paddingVertical: 12,
		borderTopWidth: 1,
		borderTopColor: colors.line,
	},
});
