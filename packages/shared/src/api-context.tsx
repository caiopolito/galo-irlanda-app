import type { ApiClient } from "@galo/api-client";
import { createContext, type ReactNode, useContext } from "react";

const ApiContext = createContext<ApiClient | null>(null);

/**
 * Entrega o client da API aos hooks compartilhados. Cada app cria o seu: o site com cookie de
 * sessão, o app com o token do Keychain (ADR 0035).
 */
export function ApiProvider({
	client,
	children,
}: {
	client: ApiClient;
	children: ReactNode;
}) {
	return <ApiContext value={client}>{children}</ApiContext>;
}

export function useApi() {
	const client = useContext(ApiContext);
	if (!client) throw new Error("useApi precisa de um <ApiProvider> acima.");
	return client;
}
