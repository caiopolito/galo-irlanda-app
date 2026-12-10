import type { ExpoConfig } from "expo/config";

// App nativo da área do sócio (ADR 0033), iOS primeiro. Marca: a logo do Galo Irlanda, nunca o escudo.
// Cliente iOS do Google (ADR 0040). Não é segredo: vai dentro do app.
const googleIosClientId =
	"933227919894-gqu3rfsmpdllue1ckb909pm7jqrigsto.apps.googleusercontent.com";
// O Google volta para o app pelo identificador do cliente ao contrário.
const googleIosScheme = googleIosClientId.split(".").reverse().join(".");

const config: ExpoConfig = {
	name: "Galo Irlanda",
	slug: "galo-irlanda",
	version: "1.0.0",
	scheme: ["galoirlanda", googleIosScheme],
	orientation: "portrait",
	userInterfaceStyle: "dark",
	icon: "./assets/icon.png",
	ios: {
		bundleIdentifier: "com.galoirlanda.app",
		supportsTablet: false,
		// O EAS liga e desliga as capacidades do App ID conforme o que está aqui.
		usesAppleSignIn: true,
		associatedDomains: ["applinks:galoirlanda.com"],
		// Só HTTPS comum: dispensa a pergunta de criptografia a cada envio à Apple.
		config: { usesNonExemptEncryption: false },
	},
	plugins: [
		"expo-router",
		"expo-font",
		"expo-secure-store",
		"expo-apple-authentication",
		"expo-web-browser",
		"expo-dev-client",
		"expo-iap",
	],
	// Projeto no Expo (EAS). Não é segredo.
	extra: {
		eas: { projectId: "af9fad44-fc4f-40f0-9340-e855037b24e1" },
		googleIosClientId,
	},
};

export default config;
