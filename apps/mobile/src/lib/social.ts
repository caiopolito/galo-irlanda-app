import * as AppleAuthentication from "expo-apple-authentication";
import * as AuthSession from "expo-auth-session";
import Constants, { ExecutionEnvironment } from "expo-constants";
import * as Crypto from "expo-crypto";
import { Platform } from "react-native";

/** No Expo Go o token sairia em nome do Expo, e a API recusa: os botões só no build próprio. */
export const socialAvailable =
	Platform.OS === "ios" &&
	Constants.executionEnvironment !== ExecutionEnvironment.StoreClient;

/** O que vai para a API (ADR 0040). */
export interface ProviderToken {
	provider: "apple" | "google";
	idToken: string;
	nonce: string;
	fullName: string | null;
	/** Só da Apple: a API guarda o acesso para revogar na exclusão (ADR 0041). */
	authorizationCode?: string | null;
}

/** O provedor recebe o SHA-256; a API, o valor. */
async function newNonce() {
	const bytes = await Crypto.getRandomBytesAsync(32);
	const nonce = Array.from(bytes, (b) => b.toString(16).padStart(2, "0")).join(
		"",
	);
	const hashed = await Crypto.digestStringAsync(
		Crypto.CryptoDigestAlgorithm.SHA256,
		nonce,
	);
	return { nonce, hashed };
}

/** `null` quando a pessoa desiste. */
export async function appleToken(): Promise<ProviderToken | null> {
	const { nonce, hashed } = await newNonce();
	try {
		const credential = await AppleAuthentication.signInAsync({
			requestedScopes: [
				AppleAuthentication.AppleAuthenticationScope.FULL_NAME,
				AppleAuthentication.AppleAuthenticationScope.EMAIL,
			],
			nonce: hashed,
		});
		if (!credential.identityToken) throw new Error("Apple sem id_token");
		// O nome só vem na primeira vez.
		const name = [
			credential.fullName?.givenName,
			credential.fullName?.familyName,
		]
			.filter(Boolean)
			.join(" ")
			.slice(0, 120);
		return {
			provider: "apple",
			idToken: credential.identityToken,
			nonce,
			fullName: name || null,
			authorizationCode: credential.authorizationCode,
		};
	} catch (error) {
		if ((error as { code?: string }).code === "ERR_REQUEST_CANCELED")
			return null;
		throw error;
	}
}

const google = {
	authorizationEndpoint: "https://accounts.google.com/o/oauth2/v2/auth",
	tokenEndpoint: "https://oauth2.googleapis.com/token",
};

/** Pela janela de entrada do sistema, com PKCE: o cliente iOS não tem segredo. `null` quando desiste. */
export async function googleToken(): Promise<ProviderToken | null> {
	const clientId: string = Constants.expoConfig?.extra?.googleIosClientId;
	const redirectUri = `${clientId.split(".").reverse().join(".")}:/oauthredirect`;
	const { nonce, hashed } = await newNonce();
	const request = new AuthSession.AuthRequest({
		clientId,
		redirectUri,
		scopes: ["openid", "email", "profile"],
		prompt: AuthSession.Prompt.SelectAccount,
		extraParams: { nonce: hashed },
	});
	const result = await request.promptAsync(google);
	if (result.type === "cancel" || result.type === "dismiss") return null;
	if (result.type !== "success") throw new Error(`Google: ${result.type}`);

	const tokens = await AuthSession.exchangeCodeAsync(
		{
			clientId,
			redirectUri,
			code: result.params.code,
			extraParams: { code_verifier: request.codeVerifier ?? "" },
		},
		google,
	);
	if (!tokens.idToken) throw new Error("Google sem id_token");
	return { provider: "google", idToken: tokens.idToken, nonce, fullName: null };
}
