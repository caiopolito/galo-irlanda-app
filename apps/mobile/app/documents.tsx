import { errorMessage, useMemberDocuments } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useState } from "react";
import { ActivityIndicator, Pressable, StyleSheet, Text } from "react-native";
import { openDocument } from "../src/lib/documents";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

/** Documentos da torcida (estatuto, atas...). Toque baixa e abre a folha de compartilhar do iOS. */
export default function Documents() {
	const documents = useMemberDocuments();
	const [opening, setOpening] = useState<string | null>(null);
	const [failure, setFailure] = useState<unknown>(null);

	const open = async (doc: NonNullable<typeof documents.data>[number]) => {
		setOpening(doc.id);
		setFailure(null);
		try {
			await openDocument(doc);
		} catch (error) {
			setFailure(error);
		} finally {
			setOpening(null);
		}
	};

	return (
		<Page title={texts.documents}>
			{documents.data ? (
				documents.data.length === 0 ? (
					<Text style={styles.text}>{texts.noDocuments}</Text>
				) : (
					documents.data.map((doc) => (
						<Pressable
							key={doc.id}
							accessibilityRole="button"
							accessibilityState={{ busy: opening === doc.id }}
							disabled={opening !== null}
							onPress={() => void open(doc)}
							style={({ pressed }) => [styles.row, pressed && styles.dim]}
						>
							<Text style={styles.name}>{doc.title}</Text>
							{opening === doc.id ? (
								<ActivityIndicator color={colors.amber} />
							) : (
								<Text style={styles.arrow} accessibilityElementsHidden>
									↓
								</Text>
							)}
						</Pressable>
					))
				)
			) : documents.isPending ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					<Text style={styles.text}>{errorMessage(documents.error)}</Text>
					<Button label={texts.retry} onPress={() => documents.refetch()} />
				</>
			)}
			{failure != null && (
				<Text style={styles.error} accessibilityRole="alert">
					{errorMessage(failure)}
				</Text>
			)}
		</Page>
	);
}

const styles = StyleSheet.create({
	row: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "space-between",
		gap: 12,
		minHeight: 56,
		paddingHorizontal: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	dim: { opacity: 0.6 },
	name: {
		flexShrink: 1,
		color: colors.text,
		fontFamily: "Figtree_700Bold",
		fontSize: 16,
	},
	arrow: { color: colors.amber, fontSize: 20 },
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	error: { color: colors.amber, fontFamily: "Figtree_700Bold" },
});
