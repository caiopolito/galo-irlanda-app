import type { ExpoConfig } from "expo/config";

// App nativo da área do sócio (ADR 0033), iOS primeiro. Marca: a logo do Galo Irlanda, nunca o escudo.
const config: ExpoConfig = {
	name: "Galo Irlanda",
	slug: "galo-irlanda",
	version: "0.1.0",
	scheme: "galoirlanda",
	orientation: "portrait",
	userInterfaceStyle: "dark",
	icon: "./assets/logo.png",
	ios: {
		bundleIdentifier: "com.galoirlanda.app",
		supportsTablet: false,
	},
	plugins: ["expo-router", "expo-font"],
	experiments: { typedRoutes: true },
};

export default config;
