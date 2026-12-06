import { errorMessage, useMemberBenefits } from "@galo/shared";
import { colors } from "@galo/tokens";
import { ActivityIndicator, StyleSheet, Text, View } from "react-native";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

/** Benefícios de sócio nos pubs parceiros. */
export default function Benefits() {
	const benefits = useMemberBenefits();

	return (
		<Page title={texts.benefits}>
			{benefits.data ? (
				benefits.data.length === 0 ? (
					<Text style={styles.text}>{texts.noBenefits}</Text>
				) : (
					benefits.data.map((benefit) => (
						<View key={benefit.id} style={styles.card}>
							<Text
								style={[styles.headline, benefit.highlight && styles.highlight]}
							>
								{benefit.headline}
							</Text>
							<Text style={styles.name}>{benefit.title}</Text>
							{benefit.description && (
								<Text style={styles.muted}>{benefit.description}</Text>
							)}
						</View>
					))
				)
			) : benefits.isPending ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					<Text style={styles.text}>{errorMessage(benefits.error)}</Text>
					<Button label={texts.retry} onPress={() => benefits.refetch()} />
				</>
			)}
		</Page>
	);
}

const styles = StyleSheet.create({
	card: {
		gap: 6,
		padding: 18,
		borderRadius: 20,
		backgroundColor: colors.surface,
	},
	headline: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 26,
	},
	// O destaque é o âmbar; verde nunca em bloco grande (docs/DESIGN.md).
	highlight: { color: colors.amber },
	name: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 16 },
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
});
