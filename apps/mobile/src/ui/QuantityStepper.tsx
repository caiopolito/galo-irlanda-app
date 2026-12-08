import { colors } from "@galo/tokens";
import { Pressable, StyleSheet, Text, View } from "react-native";
import { MAX_PER_ITEM, setQuantity } from "../lib/cart";
import { texts } from "../lib/texts";

/** "−  2  +" de um item da sacola; chegar a zero tira o item. */
export function QuantityStepper({
	variantId,
	name,
	quantity,
}: {
	variantId: string;
	name: string;
	quantity: number;
}) {
	return (
		<View style={styles.stepper}>
			<Step
				sign="−"
				label={texts.removeOne(name)}
				onPress={() => setQuantity(variantId, quantity - 1)}
			/>
			<Text style={styles.quantity}>{quantity}</Text>
			<Step
				sign="+"
				label={texts.addOne(name)}
				disabled={quantity >= MAX_PER_ITEM}
				onPress={() => setQuantity(variantId, quantity + 1)}
			/>
		</View>
	);
}

function Step({
	sign,
	label,
	disabled = false,
	onPress,
}: {
	sign: string;
	label: string;
	disabled?: boolean;
	onPress: () => void;
}) {
	return (
		<Pressable
			accessibilityRole="button"
			accessibilityLabel={label}
			accessibilityState={{ disabled }}
			disabled={disabled}
			onPress={onPress}
			style={({ pressed }) => [
				styles.step,
				(pressed || disabled) && styles.dim,
			]}
		>
			<Text style={styles.sign}>{sign}</Text>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	stepper: { flexDirection: "row", alignItems: "center", gap: 4 },
	step: {
		width: 44,
		height: 44,
		alignItems: "center",
		justifyContent: "center",
		borderRadius: 999,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	dim: { opacity: 0.4 },
	sign: { color: colors.text, fontSize: 22 },
	quantity: {
		minWidth: 28,
		textAlign: "center",
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 17,
		fontVariant: ["tabular-nums"],
	},
});
