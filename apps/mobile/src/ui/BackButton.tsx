import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { Pressable, StyleSheet } from "react-native";
import Svg, { Path } from "react-native-svg";
import { texts } from "../lib/texts";

/** Seta no canto de cima à esquerda, como nos outros apps: volta sem precisar rolar até o fim. */
export function BackButton() {
	return (
		<Pressable
			accessibilityRole="button"
			accessibilityLabel={texts.back}
			hitSlop={8}
			onPress={() => (router.canGoBack() ? router.back() : router.replace("/"))}
			style={({ pressed }) => [styles.button, pressed && styles.pressed]}
		>
			<Svg
				width={24}
				height={24}
				viewBox="0 0 24 24"
				fill="none"
				stroke={colors.text}
				strokeWidth={2}
				strokeLinecap="round"
				strokeLinejoin="round"
			>
				<Path d="M19 12H5M11 6l-6 6 6 6" />
			</Svg>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	button: {
		width: 44,
		height: 44,
		alignItems: "center",
		justifyContent: "center",
		alignSelf: "flex-start",
		marginLeft: -10,
	},
	pressed: { opacity: 0.6 },
});
