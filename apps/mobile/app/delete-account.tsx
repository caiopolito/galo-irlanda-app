import {
	ApiError,
	errorMessage,
	useAccount,
	useAccountDeletion,
	useDeleteAccount,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { useQueryClient } from "@tanstack/react-query";
import { router } from "expo-router";
import { useState } from "react";
import {
	ActivityIndicator,
	Alert,
	Linking,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { SUBSCRIPTIONS_URL } from "../src/lib/iap";
import { meKey } from "../src/lib/me";
import { clearToken } from "../src/lib/session";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Field } from "../src/ui/Field";
import { Page } from "../src/ui/Page";
import { Toggle } from "../src/ui/Toggle";

/** Excluir a conta (ADR 0028; exigência da Apple, 5.1.1(v)): avisos, e-mail digitado como confirmação e um alerta final. */
export default function DeleteAccount() {
	const account = useAccount();
	const check = useAccountDeletion();
	const queryClient = useQueryClient();
	const [confirmEmail, setConfirmEmail] = useState("");
	const [keepForNewsletter, setKeep] = useState(false);
	const remove = useDeleteAccount();
	const error = remove.error instanceof ApiError ? remove.error : null;

	const erase = () =>
		remove.mutate(
			{ confirmEmail, keepForNewsletter },
			{
				onSuccess: async () => {
					// A conta já foi anonimizada: o aparelho esquece a sessão e volta ao início.
					await clearToken();
					queryClient.removeQueries({ queryKey: ["member"] });
					queryClient.setQueryData(meKey, null);
					router.replace("/");
				},
			},
		);
	const ask = () =>
		Alert.alert(texts.deleteSure, texts.deleteSureBody, [
			{ text: texts.neverMind, style: "cancel" },
			{ text: texts.deleteForGood, style: "destructive", onPress: erase },
		]);

	if (!check.data || !account.data)
		return (
			<Page title={texts.deleteTitle}>
				{check.isError || account.isError ? (
					<>
						<Text style={styles.text}>
							{errorMessage(check.error ?? account.error)}
						</Text>
						<Button
							label={texts.retry}
							onPress={() => {
								void check.refetch();
								void account.refetch();
							}}
						/>
					</>
				) : (
					<ActivityIndicator color={colors.amber} />
				)}
			</Page>
		);

	return (
		<Page title={texts.deleteTitle}>
			<Text style={styles.text}>{texts.deleteLead}</Text>
			{check.data.blocker ? (
				<Text style={styles.notice}>{check.data.blocker}</Text>
			) : (
				<View style={styles.form}>
					{check.data.appleStillBilling && (
						<>
							<Text style={styles.notice}>{texts.appleStillBilling}</Text>
							<Button
								variant="link"
								label={texts.manageSubscription}
								onPress={() => Linking.openURL(SUBSCRIPTIONS_URL)}
							/>
						</>
					)}
					{check.data.losesPaidTime && (
						<Text style={styles.notice}>{texts.losesTime}</Text>
					)}
					{check.data.pendingKit && (
						<Text style={styles.notice}>{texts.pendingKit}</Text>
					)}
					<Toggle
						label={texts.keepNews}
						value={keepForNewsletter}
						onChange={setKeep}
					/>
					<Field
						label={texts.typeEmail(account.data.email)}
						autoCapitalize="none"
						autoCorrect={false}
						keyboardType="email-address"
						value={confirmEmail}
						onChangeText={setConfirmEmail}
						error={error?.field("confirmEmail")}
					/>
					{remove.isError && !error?.field("confirmEmail") && (
						<Text style={styles.error} accessibilityRole="alert">
							{error?.field("account") ?? errorMessage(remove.error)}
						</Text>
					)}
					<Button
						label={texts.deleteForGood}
						busy={remove.isPending}
						disabled={!confirmEmail.includes("@")}
						onPress={ask}
					/>
				</View>
			)}
		</Page>
	);
}

const styles = StyleSheet.create({
	form: { gap: 16 },
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	notice: {
		padding: 14,
		borderRadius: 16,
		backgroundColor: colors.surface,
		color: colors.amber,
		fontFamily: "Figtree_700Bold",
	},
	error: { color: colors.amber, fontFamily: "Figtree_700Bold", fontSize: 13 },
});
