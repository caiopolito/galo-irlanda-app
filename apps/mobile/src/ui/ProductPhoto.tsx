import { photoUrl } from "@galo/shared";
import { colors } from "@galo/tokens";
import { Image, StyleSheet, Text, View } from "react-native";
import { texts } from "../lib/texts";

/** A foto quadrada do produto, ou o lugar dela enquanto não tem. */
export function ProductPhoto({
	url,
	name,
	width,
	caption = true,
}: {
	url: string | null;
	name: string;
	width: 480 | 1024;
	/** Na miniatura o aviso de "sem foto" não cabe. */
	caption?: boolean;
}) {
	return url ? (
		<Image
			source={{ uri: photoUrl(url, width) }}
			accessibilityLabel={name}
			style={styles.photo}
		/>
	) : (
		<View style={[styles.photo, styles.missing]}>
			{caption && <Text style={styles.text}>{texts.noPhoto}</Text>}
		</View>
	);
}

const styles = StyleSheet.create({
	photo: { width: "100%", aspectRatio: 1, borderRadius: 14 },
	missing: {
		alignItems: "center",
		justifyContent: "center",
		backgroundColor: colors.line,
	},
	text: { color: colors.muted, fontFamily: "Figtree_400Regular", fontSize: 13 },
});
