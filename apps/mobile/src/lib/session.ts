import * as SecureStore from "expo-secure-store";
import { storageScope } from "./config";
import { forget } from "./offline";

// O token da sessão só no Keychain, nunca em armazenamento comum (ADR 0035).
const KEY = `galo.session${storageScope}`;

let cached: string | null | undefined;

export async function readToken() {
	if (cached === undefined) cached = await SecureStore.getItemAsync(KEY);
	return cached;
}

export async function saveToken(token: string) {
	await SecureStore.setItemAsync(KEY, token, {
		// Não vai para o backup nem para outro aparelho.
		keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
	});
	cached = token;
}

export async function clearToken() {
	await SecureStore.deleteItemAsync(KEY);
	cached = null;
	forget();
}
