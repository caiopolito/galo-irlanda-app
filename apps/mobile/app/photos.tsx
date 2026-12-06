import {
	errorMessage,
	photoUrl,
	useMyPhotos,
	useUntagPhoto,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { useState } from "react";
import { ActivityIndicator, Image, StyleSheet, Text, View } from "react-native";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

/** Fotos em que o sócio foi marcado, cada uma com "Tirar minha marcação" (ADR 0010). */
export default function Photos() {
	const photos = useMyPhotos();
	const [removed, setRemoved] = useState(false);
	const untag = useUntagPhoto();

	return (
		<Page title={texts.photos}>
			{photos.data ? (
				photos.data.total === 0 ? (
					<Text style={styles.text}>{texts.noPhotos}</Text>
				) : (
					<>
						<Text style={styles.muted}>
							{texts.photosTotal(photos.data.total)}
						</Text>
						{photos.data.photos.map((photo) => (
							<View key={photo.id} style={styles.item}>
								<Image
									source={{ uri: photoUrl(photo.baseUrl, 1024) }}
									accessibilityLabel={photo.altText ?? photo.title ?? ""}
									style={[
										styles.photo,
										{ aspectRatio: photo.width / photo.height },
									]}
								/>
								<Button
									variant="link"
									label={
										untag.isPending && untag.variables === photo.id
											? texts.untagging
											: texts.untag
									}
									disabled={untag.isPending}
									onPress={() => {
										setRemoved(false);
										untag.mutate(photo.id, {
											onSuccess: () => setRemoved(true),
										});
									}}
								/>
							</View>
						))}
						{untag.isError && (
							<Text style={styles.error} accessibilityRole="alert">
								{errorMessage(untag.error)}
							</Text>
						)}
						{removed && <Text style={styles.ok}>{texts.tagRemoved}</Text>}
					</>
				)
			) : photos.isPending ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					<Text style={styles.text}>{errorMessage(photos.error)}</Text>
					<Button label={texts.retry} onPress={() => photos.refetch()} />
				</>
			)}
		</Page>
	);
}

const styles = StyleSheet.create({
	item: { gap: 4 },
	photo: { width: "100%", borderRadius: 20, backgroundColor: colors.surface },
	muted: {
		color: colors.muted,
		fontFamily: "Figtree_400Regular",
		fontSize: 14,
	},
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	ok: { color: colors.green, fontFamily: "Figtree_700Bold" },
	error: { color: colors.amber, fontFamily: "Figtree_700Bold" },
});
