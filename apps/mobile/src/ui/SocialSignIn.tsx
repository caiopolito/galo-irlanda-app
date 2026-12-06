import { ApiError, errorMessage, unwrap, useApi } from "@galo/shared";
import { colors, radius } from "@galo/tokens";
import { useMutation } from "@tanstack/react-query";
import * as AppleAuthentication from "expo-apple-authentication";
import { Image, Pressable, StyleSheet, Text, View } from "react-native";
import { appleToken, googleToken, type ProviderToken } from "../lib/social";
import { texts } from "../lib/texts";

const HEIGHT = 50;
// O botão da Apple escreve com 43% da altura; o do Google acompanha.
const TITLE = HEIGHT * 0.43;

/** Os botões da Apple e do Google; `onSession` recebe o token da sessão do app. */
export function SocialSignIn({
	onSession,
}: {
	onSession: (token: string) => Promise<void>;
}) {
	const api = useApi();
	const signIn = useMutation({
		mutationFn: async (ask: () => Promise<ProviderToken | null>) => {
			const answer = await ask();
			if (!answer) return;
			const { provider, ...body } = answer;
			const session = await unwrap(
				api.POST("/api/auth/native/{provider}", {
					params: { path: { provider } },
					body,
				}),
			);
			await onSession(session.sessionToken);
		},
		onError: (error) => {
			if (__DEV__) console.warn("Entrada não concluída", error);
		},
	});
	const start = (ask: () => Promise<ProviderToken | null>) => {
		if (!signIn.isPending) signIn.mutate(ask);
	};

	return (
		<View style={[styles.buttons, signIn.isPending && styles.dim]}>
			{/* O botão da Apple é o do próprio sistema. */}
			<AppleAuthentication.AppleAuthenticationButton
				buttonType={AppleAuthentication.AppleAuthenticationButtonType.CONTINUE}
				buttonStyle={AppleAuthentication.AppleAuthenticationButtonStyle.WHITE}
				cornerRadius={HEIGHT / 2}
				style={styles.apple}
				onPress={() => start(appleToken)}
			/>
			{/* O do Google segue as regras de marca: tema claro, "G" oficial sem editar. */}
			<Pressable
				accessibilityRole="button"
				disabled={signIn.isPending}
				onPress={() => start(googleToken)}
				style={({ pressed }) => [styles.google, pressed && styles.dim]}
			>
				<Image source={require("../../assets/google-g.png")} style={styles.g} />
				{/* Como o da Apple, não cresce com o tamanho de letra do aparelho. */}
				<Text
					allowFontScaling={false}
					numberOfLines={1}
					style={styles.googleText}
				>
					{texts.continueGoogle}
				</Text>
			</Pressable>
			{signIn.isError && (
				<Text accessibilityRole="alert" style={styles.error}>
					{signIn.error instanceof ApiError
						? errorMessage(signIn.error)
						: texts.externalFailed}
				</Text>
			)}
		</View>
	);
}

const styles = StyleSheet.create({
	buttons: { gap: 12 },
	dim: { opacity: 0.6 },
	apple: { width: "100%", height: HEIGHT },
	google: {
		flexDirection: "row",
		alignItems: "center",
		justifyContent: "center",
		gap: 10,
		height: HEIGHT,
		borderWidth: 1,
		borderColor: colors.googleLine,
		borderRadius: radius.pill,
		backgroundColor: colors.white,
	},
	g: { width: TITLE, height: TITLE, resizeMode: "contain" },
	// Letra do sistema, como a do botão da Apple ao lado.
	googleText: { color: colors.googleText, fontSize: TITLE, fontWeight: "600" },
	error: { color: colors.dangerText, fontFamily: "Figtree_400Regular" },
});
