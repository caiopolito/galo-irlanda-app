import { unwrap, useApi } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useQuery } from "@tanstack/react-query";
import { Alert, Linking, StyleSheet, Text } from "react-native";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Page } from "../src/ui/Page";

// Sem rede, ou sem e-mail nas Configurações do admin, o contato continua existindo.
const FALLBACK_EMAIL = "admin@galoirlanda.com";

/** Fale com a gente (Apple 1.5), aberta também para quem não entrou. Os endereços vêm das Configurações do admin. */
export default function Contact() {
	const api = useApi();
	const site = useQuery({
		queryKey: ["public", "landing"],
		queryFn: () => unwrap(api.GET("/api/public/landing")),
	});
	const email = site.data?.settings.contactEmail || FALLBACK_EMAIL;
	const instagram = site.data?.settings.instagramUrl;

	const writeUs = async () => {
		try {
			await Linking.openURL(`mailto:${email}`);
		} catch {
			// Sem app de e-mail no aparelho: pelo menos o endereço aparece.
			Alert.alert(texts.contactUs, email);
		}
	};

	return (
		<Page title={texts.contactUs}>
			<Text style={styles.text}>{texts.contactLead}</Text>
			<Text style={styles.email} selectable>
				{email}
			</Text>
			<Button label={texts.writeUs} onPress={writeUs} />
			{instagram && (
				<Button
					variant="link"
					label="Instagram"
					onPress={() => void Linking.openURL(instagram)}
				/>
			)}
		</Page>
	);
}

const styles = StyleSheet.create({
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 16,
		lineHeight: 24,
	},
	email: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 18 },
});
