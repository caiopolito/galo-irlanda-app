import type { Schemas } from "@galo/api-client";
import {
	errorMessage,
	formatDayMonth,
	formatMoney,
	formatTime,
	useShopProducts,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { useLocalSearchParams } from "expo-router";
import { useState } from "react";
import {
	ActivityIndicator,
	Pressable,
	ScrollView,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { setQuantity, useCart } from "../../src/lib/cart";
import { texts } from "../../src/lib/texts";
import { BackButton } from "../../src/ui/BackButton";
import { BagBar } from "../../src/ui/BagBar";
import { Button } from "../../src/ui/Button";
import { ProductPhoto } from "../../src/ui/ProductPhoto";
import { QuantityStepper } from "../../src/ui/QuantityStepper";

type Product = Schemas["ListShopProductsResponse"]["products"][number];
type Variant = Product["variants"][number];

/** A página do produto: foto, descrição, tamanho e quantidade. Os dados são os da vitrine. */
export default function ProductPage() {
	const { id } = useLocalSearchParams<{ id: string }>();
	const shop = useShopProducts();
	const product = shop.data?.products.find((p) => p.id === id);

	return (
		<SafeAreaView style={styles.screen}>
			<ScrollView contentContainerStyle={styles.content}>
				<BackButton />
				{product ? (
					<Details product={product} />
				) : shop.isPending ? (
					<ActivityIndicator color={colors.amber} />
				) : (
					<Text style={styles.text}>
						{shop.data ? texts.productGone : errorMessage(shop.error)}
					</Text>
				)}
			</ScrollView>
			<BagBar />
		</SafeAreaView>
	);
}

function Details({ product }: { product: Product }) {
	// Com mais de um tamanho nada vem escolhido: ninguém leva o errado sem ver.
	const [chosen, setChosen] = useState<string | null>(null);
	const sizes = product.variants.length > 1;
	const variant = sizes
		? product.variants.find((v) => v.id === chosen)
		: product.variants[0];
	const shown = variant ?? product.variants[0];
	const available = product.variants.some((v) => v.available);
	const closes = product.batch ? new Date(product.batch.closesAt) : null;

	return (
		<>
			<ProductPhoto url={product.photoUrl} name={product.name} width={1024} />
			<Text style={styles.title} accessibilityRole="header">
				{product.name}
			</Text>
			<View>
				<Text style={styles.price}>{formatMoney(shown.priceCents)}</Text>
				{product.memberDiscountPercent > 0 && (
					<Text style={styles.member}>
						{texts.memberPrice(formatMoney(shown.memberPriceCents))}
					</Text>
				)}
			</View>
			{product.description && (
				<Text style={styles.text}>{product.description}</Text>
			)}
			{product.kind === "batch" &&
				(product.batch && closes ? (
					<Text style={styles.muted}>
						{texts.batchOpen(
							`${formatDayMonth(closes, "dublin")} ${formatTime(closes, "dublin")} ${texts.dublin} (${formatTime(closes, "bh")} ${texts.bh})`,
							product.batch.ordered,
							product.batch.minimumQuantity,
						)}
					</Text>
				) : (
					<Text style={styles.muted}>{texts.batchClosed}</Text>
				))}

			{available && sizes && (
				<SizePicker
					variants={product.variants}
					chosen={variant}
					onChoose={setChosen}
				/>
			)}
			{available ? (
				<Quantity variant={variant} />
			) : (
				product.kind === "stock" && (
					<Text style={styles.price}>{texts.soldOut}</Text>
				)
			)}
		</>
	);
}

/** Lista que abre no próprio lugar: o iOS não tem um "dropdown" nativo sem biblioteca. */
function SizePicker({
	variants,
	chosen,
	onChoose,
}: {
	variants: Variant[];
	chosen: Variant | undefined;
	onChoose: (id: string) => void;
}) {
	const [open, setOpen] = useState(false);
	const cart = useCart();
	return (
		<View style={styles.picker}>
			<Pressable
				accessibilityRole="button"
				accessibilityState={{ expanded: open }}
				onPress={() => setOpen(!open)}
				style={styles.option}
			>
				<Text style={[styles.optionText, styles.grow]}>
					{chosen ? `${texts.size}: ${chosen.label}` : texts.chooseSize}
				</Text>
				<Text style={styles.optionText}>{open ? "▴" : "▾"}</Text>
			</Pressable>
			{open &&
				variants.map((v) => (
					<Pressable
						key={v.id}
						accessibilityRole="radio"
						accessibilityState={{
							selected: v.id === chosen?.id,
							disabled: !v.available,
						}}
						disabled={!v.available}
						onPress={() => {
							onChoose(v.id);
							setOpen(false);
						}}
						style={[styles.option, styles.divided]}
					>
						<Text
							style={[
								styles.optionText,
								styles.grow,
								v.id === chosen?.id && styles.selected,
								!v.available && styles.dim,
							]}
						>
							{v.label}
						</Text>
						<Text style={styles.muted}>
							{!v.available
								? texts.soldOut
								: cart[v.id]
									? texts.inBag(cart[v.id])
									: formatMoney(v.priceCents)}
						</Text>
					</Pressable>
				))}
		</View>
	);
}

/** "Pôr na sacola" e, depois, quantos do tamanho escolhido já estão lá. */
function Quantity({ variant }: { variant: Variant | undefined }) {
	const cart = useCart();
	const quantity = variant ? (cart[variant.id] ?? 0) : 0;
	if (variant && !variant.available)
		return <Text style={styles.price}>{texts.soldOut}</Text>;
	if (!variant || quantity === 0)
		return (
			<Button
				label={texts.addToBag}
				disabled={!variant}
				onPress={() => variant && setQuantity(variant.id, 1)}
			/>
		);
	return (
		<View style={styles.stepper}>
			<Text style={[styles.optionText, styles.grow]}>{texts.inYourBag}</Text>
			<QuantityStepper
				variantId={variant.id}
				name={variant.label}
				quantity={quantity}
			/>
		</View>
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
	price: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 20,
		fontVariant: ["tabular-nums"],
	},
	member: { color: colors.green, fontFamily: "Figtree_400Regular" },
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
		lineHeight: 22,
	},
	muted: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 13,
	},
	picker: {
		borderRadius: 20,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	option: {
		flexDirection: "row",
		alignItems: "center",
		gap: 12,
		minHeight: 52,
		paddingHorizontal: 18,
	},
	divided: { borderTopWidth: 1, borderTopColor: colors.line },
	optionText: {
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 16,
	},
	selected: { color: colors.amber },
	grow: { flex: 1 },
	stepper: {
		flexDirection: "row",
		alignItems: "center",
		gap: 4,
		minHeight: 52,
	},
	dim: { opacity: 0.4 },
});
