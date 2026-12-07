import { unwrap, useApi } from "@galo/shared";
import { useQuery } from "@tanstack/react-query";
import { openBrowserAsync } from "expo-web-browser";
import { Alert, Linking, StyleSheet, View } from "react-native";
import { texts } from "../lib/texts";
import { Button } from "./Button";

// Sem rede, ou sem e-mail nas Configurações do admin, o contato continua existindo.
const FALLBACK_EMAIL = "admin@galoirlanda.com";

/** Política de privacidade e contato, exigidos pela Apple (5.1.1(i) e 1.5) também para quem não entrou. */
export function LegalLinks() {
	const api = useApi();
	const site = useQuery({
		queryKey: ["public", "landing"],
		queryFn: () => unwrap(api.GET("/api/public/landing")),
	});

	const contact = async () => {
		const email = site.data?.settings.contactEmail || FALLBACK_EMAIL;
		try {
			await Linking.openURL(`mailto:${email}`);
		} catch {
			// Sem app de e-mail no aparelho: pelo menos o endereço aparece.
			Alert.alert(texts.contactUs, email);
		}
	};

	return (
		<View style={styles.links}>
			<Button
				variant="link"
				label={texts.privacy}
				onPress={() => void openBrowserAsync(texts.privacyUrl)}
			/>
			<Button variant="link" label={texts.contactUs} onPress={contact} />
		</View>
	);
}

const styles = StyleSheet.create({
	links: {
		flexDirection: "row",
		flexWrap: "wrap",
		justifyContent: "center",
		columnGap: 24,
	},
});
