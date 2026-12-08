import type { Schemas } from "@galo/api-client";
import { errorMessage, formatMoney, useShopProducts } from "@galo/shared";
import { colors } from "@galo/tokens";
import { router } from "expo-router";
import {
	ActivityIndicator,
	Pressable,
	RefreshControl,
	ScrollView,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { texts } from "../lib/texts";
import { BagBar } from "./BagBar";
import { Button } from "./Button";
import { ProductPhoto } from "./ProductPhoto";

type Product = Schemas["ListShopProductsResponse"]["products"][number];

/** A vitrine: usada na aba do sócio e na tela aberta para quem não é (o cabeçalho vem de quem chama). */
export function Shop({ header }: { header: React.ReactNode }) {
	const shop = useShopProducts();

	return (
		<View style={styles.screen}>
			<ScrollView
				contentContainerStyle={styles.content}
				refreshControl={
					<RefreshControl
						refreshing={shop.isRefetching}
						onRefresh={() => void shop.refetch()}
						tintColor={colors.amber}
					/>
				}
			>
				{header}
				{shop.data ? (
					shop.data.products.length === 0 ? (
						<Text style={styles.text}>{texts.shopEmpty}</Text>
					) : (
						<View style={styles.grid}>
							{shop.data.products.map((product) => (
								<ProductCard key={product.id} product={product} />
							))}
						</View>
					)
				) : shop.isPending ? (
					<ActivityIndicator color={colors.amber} />
				) : (
					<>
						<Text style={styles.text}>{errorMessage(shop.error)}</Text>
						<Button label={texts.retry} onPress={() => shop.refetch()} />
					</>
				)}
			</ScrollView>
			<BagBar />
		</View>
	);
}

function ProductCard({ product }: { product: Product }) {
	const prices = product.variants.map((v) => v.priceCents);
	const lowest = formatMoney(Math.min(...prices));
	const available = product.variants.some((v) => v.available);
	return (
		<Pressable
			accessibilityRole="button"
			onPress={() =>
				router.push({ pathname: "/product/[id]", params: { id: product.id } })
			}
			style={({ pressed }) => [styles.card, pressed && styles.pressed]}
		>
			<ProductPhoto url={product.photoUrl} name={product.name} width={480} />
			<Text style={styles.name} numberOfLines={2}>
				{product.name}
			</Text>
			<Text style={styles.price}>
				{prices.some((p) => p !== prices[0]) ? texts.fromPrice(lowest) : lowest}
			</Text>
			{!available && (
				<Text style={styles.muted}>
					{product.kind === "batch" ? texts.ordersClosed : texts.soldOut}
				</Text>
			)}
		</Pressable>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1 },
	content: { padding: 20, gap: 16 },
	grid: {
		flexDirection: "row",
		flexWrap: "wrap",
		justifyContent: "space-between",
		rowGap: 12,
	},
	card: {
		width: "48.5%",
		gap: 6,
		padding: 10,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	pressed: { opacity: 0.7 },
	name: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 15 },
	price: {
		color: colors.text,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
		fontVariant: ["tabular-nums"],
	},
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
});
