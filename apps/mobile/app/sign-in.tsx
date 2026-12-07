import { errorMessage, unwrap, useApi } from "@galo/shared";
import { colors } from "@galo/tokens";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { router, useLocalSearchParams } from "expo-router";
import { useEffect, useRef, useState } from "react";
import {
	KeyboardAvoidingView,
	Platform,
	StyleSheet,
	Text,
	TextInput,
	View,
} from "react-native";
import { SafeAreaView } from "react-native-safe-area-context";
import { meKey } from "../src/lib/me";
import { saveToken } from "../src/lib/session";
import { socialAvailable } from "../src/lib/social";
import { texts } from "../src/lib/texts";
import { BackButton } from "../src/ui/BackButton";
import { Button } from "../src/ui/Button";
import { LegalLinks } from "../src/ui/LegalLinks";
import { SocialSignIn } from "../src/ui/SocialSignIn";

/**
 * Entrar (ADR 0040): Apple ou Google; o código por e-mail fica em "Outras opções", como no site. No Expo Go
 * só há o código. O token da sessão vai para o Keychain.
 */
export default function SignIn() {
	const api = useApi();
	const queryClient = useQueryClient();
	const [email, setEmail] = useState("");
	const [code, setCode] = useState("");
	const [byEmail, setByEmail] = useState(!socialAvailable);

	const enter = async (token: string) => {
		await saveToken(token);
		await queryClient.invalidateQueries({ queryKey: meKey });
		// Aberta por link ou depois de recarregar, não há tela anterior.
		if (router.canGoBack()) router.back();
		else router.replace("/");
	};

	// Link do e-mail aberto pelo link universal (`/sign-in?token=...`): entra sozinho, uma vez só.
	const { token } = useLocalSearchParams<{ token?: string }>();
	const link = useMutation({
		mutationFn: async (linkToken: string) => {
			const session = await unwrap(
				api.POST("/api/auth/magic-link/consume", {
					body: { token: linkToken, client: "native" },
				}),
			);
			if (!session.sessionToken) throw new Error(texts.linkInvalid);
			await enter(session.sessionToken);
		},
	});
	const consumed = useRef(false);
	useEffect(() => {
		if (!token || consumed.current) return;
		consumed.current = true;
		link.mutate(token);
	}, [token, link]);

	const request = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/auth/magic-link", {
					body: { email: email.trim(), client: "native" },
				}),
			),
	});
	const confirm = useMutation({
		mutationFn: async (typed: string) => {
			const session = await unwrap(
				api.POST("/api/auth/magic-link/code", {
					body: { email: email.trim(), code: typed },
				}),
			);
			await enter(session.sessionToken);
		},
	});

	const waitingCode = request.isSuccess;
	const error = confirm.error ?? request.error ?? link.error;

	const typeCode = (value: string) => {
		const digits = value.replace(/\D/g, "").slice(0, 6);
		setCode(digits);
		if (digits.length === 6 && !confirm.isPending) confirm.mutate(digits);
	};

	const startOver = () => {
		setCode("");
		confirm.reset();
		request.reset();
	};

	return (
		<SafeAreaView style={styles.screen}>
			<View style={styles.top}>
				<BackButton />
			</View>
			<KeyboardAvoidingView
				behavior={Platform.OS === "ios" ? "padding" : undefined}
				style={styles.content}
			>
				<Text style={styles.title}>{texts.signIn}</Text>
				{link.isPending && <Text style={styles.lead}>{texts.signingIn}</Text>}
				{(waitingCode || byEmail) && (
					<Text style={styles.lead}>
						{waitingCode ? texts.codeLead(email.trim()) : texts.emailLead}
					</Text>
				)}
				{!waitingCode && socialAvailable && <SocialSignIn onSession={enter} />}
				{!byEmail && (
					<Button
						variant="link"
						label={texts.otherOptions}
						onPress={() => setByEmail(true)}
					/>
				)}
				{waitingCode ? (
					<View style={styles.form}>
						<Text style={styles.label}>{texts.code}</Text>
						<TextInput
							key="code"
							accessibilityLabel={texts.code}
							autoFocus
							keyboardType="number-pad"
							textContentType="oneTimeCode"
							autoComplete="one-time-code"
							value={code}
							onChangeText={typeCode}
							style={[styles.input, styles.codeInput]}
						/>
						<Button
							label={texts.confirm}
							busy={confirm.isPending}
							disabled={code.length !== 6}
							onPress={() => confirm.mutate(code)}
						/>
						<Button variant="link" label={texts.again} onPress={startOver} />
					</View>
				) : byEmail ? (
					<View style={styles.form}>
						<Text style={styles.label}>{texts.email}</Text>
						<TextInput
							key="email"
							accessibilityLabel={texts.email}
							autoFocus
							autoCapitalize="none"
							autoCorrect={false}
							keyboardType="email-address"
							textContentType="emailAddress"
							autoComplete="email"
							value={email}
							onChangeText={setEmail}
							onSubmitEditing={() => email.includes("@") && request.mutate()}
							style={styles.input}
						/>
						<Button
							label={texts.sendCode}
							busy={request.isPending}
							disabled={!email.includes("@")}
							onPress={() => request.mutate()}
						/>
					</View>
				) : null}
				{error && (
					<Text accessibilityRole="alert" style={styles.error}>
						{errorMessage(error)}
					</Text>
				)}
			</KeyboardAvoidingView>
			<LegalLinks />
		</SafeAreaView>
	);
}

const styles = StyleSheet.create({
	screen: { flex: 1, backgroundColor: colors.bg },
	top: { paddingHorizontal: 24, paddingTop: 8 },
	content: { flex: 1, justifyContent: "center", gap: 20, padding: 24 },
	title: {
		color: colors.text,
		fontFamily: "YoungSerif_400Regular",
		fontSize: 34,
	},
	lead: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 16,
		lineHeight: 24,
	},
	form: { gap: 12 },
	label: { color: colors.muted, fontFamily: "Figtree_700Bold", fontSize: 13 },
	input: {
		minHeight: 52,
		paddingHorizontal: 16,
		borderWidth: 1,
		borderColor: colors.lineStrong,
		borderRadius: 14,
		backgroundColor: colors.surface,
		color: colors.text,
		fontFamily: "Figtree_400Regular",
		fontSize: 17,
	},
	codeInput: {
		textAlign: "center",
		fontFamily: "Figtree_700Bold",
		fontSize: 28,
		letterSpacing: 8,
	},
	error: { color: colors.dangerText, fontFamily: "Figtree_400Regular" },
});
