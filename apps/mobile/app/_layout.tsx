import {
	Figtree_400Regular,
	Figtree_700Bold,
} from "@expo-google-fonts/figtree";
import { ReenieBeanie_400Regular } from "@expo-google-fonts/reenie-beanie";
import { YoungSerif_400Regular } from "@expo-google-fonts/young-serif";
import { ApiProvider, isBelowMinimum, unwrap } from "@galo/shared";
import { colors } from "@galo/tokens";
import {
	QueryClient,
	QueryClientProvider,
	useQuery,
} from "@tanstack/react-query";
import Constants from "expo-constants";
import { useFonts } from "expo-font";
import { Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { useState } from "react";
import { SafeAreaProvider } from "react-native-safe-area-context";
import { api } from "../src/lib/api";
import { UpdateRequired } from "../src/ui/UpdateRequired";

/** Versão mínima que a API aceita. Sem resposta (rede, API fria), o app abre normalmente. */
function useUpdateRequired() {
	const { data } = useQuery({
		queryKey: ["app-config"],
		queryFn: () => unwrap(api.GET("/api/public/app-config")),
		staleTime: 10 * 60_000,
		retry: false,
	});
	const current = Constants.expoConfig?.version;
	return (
		!!data && !!current && isBelowMinimum(current, data.minSupportedVersion)
	);
}

function Root() {
	const updateRequired = useUpdateRequired();
	if (updateRequired) return <UpdateRequired />;
	return (
		<Stack
			screenOptions={{
				headerShown: false,
				contentStyle: { backgroundColor: colors.bg },
			}}
		/>
	);
}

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
					<Root />
				</SafeAreaProvider>
			</ApiProvider>
		</QueryClientProvider>
	);
}
