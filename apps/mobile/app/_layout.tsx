import {
	Figtree_400Regular,
	Figtree_700Bold,
} from "@expo-google-fonts/figtree";
import { ReenieBeanie_400Regular } from "@expo-google-fonts/reenie-beanie";
import { YoungSerif_400Regular } from "@expo-google-fonts/young-serif";
import { ApiProvider } from "@galo/shared";
import { colors } from "@galo/tokens";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useFonts } from "expo-font";
import { Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { useState } from "react";
import { SafeAreaProvider } from "react-native-safe-area-context";
import { api } from "../src/lib/api";

export default function RootLayout() {
	const [queryClient] = useState(() => new QueryClient());
	const [fontsLoaded, fontError] = useFonts({
		Figtree_400Regular,
		Figtree_700Bold,
		YoungSerif_400Regular,
		ReenieBeanie_400Regular,
	});
	// Sem as fontes o app ainda abre, com a do sistema.
	if (!fontsLoaded && !fontError) return null;

	return (
		<QueryClientProvider client={queryClient}>
			<ApiProvider client={api}>
				<SafeAreaProvider>
					<StatusBar style="light" />
					<Stack
						screenOptions={{
							headerShown: false,
							contentStyle: { backgroundColor: colors.bg },
						}}
					/>
				</SafeAreaProvider>
			</ApiProvider>
		</QueryClientProvider>
	);
}
