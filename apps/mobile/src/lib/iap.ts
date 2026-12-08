import { unwrap, useApi } from "@galo/shared";
import { useQuery } from "@tanstack/react-query";
import Constants, { ExecutionEnvironment } from "expo-constants";
import { Platform } from "react-native";

/** Onde a pessoa muda ou cancela a assinatura feita pela Apple. */
export const SUBSCRIPTIONS_URL = "https://apps.apple.com/account/subscriptions";
/** O contrato de uso padrão da Apple, que a tela de assinatura precisa mostrar. */
export const TERMS_URL =
	"https://www.apple.com/legal/internet-services/itunes/dev/stdeula/";

export const appleMembershipKey = ["account", "membership", "apple"] as const;

/** Produtos, marca da conta e se dá para assinar (ADR 0044). */
export function useAppleMembership(enabled = true) {
	const api = useApi();
	return useQuery({
		queryKey: appleMembershipKey,
		queryFn: () => unwrap(api.GET("/api/account/membership/apple")),
		enabled: enabled && Platform.OS === "ios",
	});
}

/**
 * A compra pela Apple, ou `null` onde ela não existe (Expo Go, build sem o módulo). O `require` fica aqui dentro
 * porque importar o pacote sem o código nativo derrubaria o app.
 */
export function loadStore(): typeof import("expo-iap") | null {
	if (
		Platform.OS !== "ios" ||
		Constants.executionEnvironment === ExecutionEnvironment.StoreClient
	)
		return null;
	try {
		return require("expo-iap") as typeof import("expo-iap");
	} catch {
		return null;
	}
}
