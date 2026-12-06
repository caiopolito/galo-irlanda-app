import type { Schemas } from "@galo/api-client";
import {
	ApiError,
	errorMessage,
	joinPhone,
	splitPhone,
	useAccount,
	useCities,
	useUpdateAccount,
} from "@galo/shared";
import { colors } from "@galo/tokens";
import { router } from "expo-router";
import { useState } from "react";
import {
	ActivityIndicator,
	Alert,
	Pressable,
	StyleSheet,
	Text,
	View,
} from "react-native";
import { texts } from "../src/lib/texts";
import { Button } from "../src/ui/Button";
import { Field } from "../src/ui/Field";
import { Page } from "../src/ui/Page";
import { Toggle } from "../src/ui/Toggle";

/** Seus dados: o mesmo perfil do site (nome, telefone, cidade, novidades e marcação em fotos). */
export default function Account() {
	const account = useAccount();

	return (
		<Page title={texts.myData}>
			{account.data ? (
				<AccountForm account={account.data} />
			) : account.isPending ? (
				<ActivityIndicator color={colors.amber} />
			) : (
				<>
					<Text style={styles.text}>{errorMessage(account.error)}</Text>
					<Button label={texts.retry} onPress={() => account.refetch()} />
				</>
			)}
		</Page>
	);
}

function AccountForm({ account }: { account: Schemas["GetAccountResponse"] }) {
	const cities = useCities();
	const member = account.memberNumber !== null;
	const [values, setValues] = useState({
		displayName: account.displayName,
		fullName: account.fullName ?? "",
		phone: account.phone ? joinPhone(splitPhone(account.phone)) : "",
		cityCode: account.cityCode ?? "",
		newsletter: account.newsletter,
		photoTagOptIn: account.photoTagOptIn ?? false,
	});
	const [saved, setSaved] = useState(false);
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => {
		setSaved(false);
		setValues((v) => ({ ...v, [key]: value }));
	};
	const save = useUpdateAccount();
	const error = save.error instanceof ApiError ? save.error : null;

	const submit = () =>
		save.mutate(
			{
				...values,
				phone: joinPhone(splitPhone(values.phone)),
				cityCode: values.cityCode || null,
				photoTagOptIn: member ? values.photoTagOptIn : null,
				version: account.version,
			},
			{ onSuccess: () => setSaved(true) },
		);
	const confirmAndSave = () => {
		if (account.photoTagOptIn && !values.photoTagOptIn)
			return Alert.alert(texts.untagConfirmTitle, texts.untagConfirmBody, [
				{ text: texts.cancel, style: "cancel" },
				{ text: texts.turnOff, onPress: submit },
			]);
		submit();
	};

	return (
		<View style={styles.form}>
			{!account.phone && (
				<Text style={styles.notice}>{texts.phoneMissing}</Text>
			)}
			<Text style={styles.text}>
				{texts.loginEmail} <Text style={styles.strong}>{account.email}</Text>
			</Text>
			<Field
				label={texts.displayName}
				autoComplete="nickname"
				maxLength={80}
				value={values.displayName}
				onChangeText={(v) => set("displayName", v)}
				error={error?.field("displayName")}
			/>
			<Field
				label={texts.fullName}
				hint={member ? texts.nameOnCard : undefined}
				autoComplete="name"
				maxLength={120}
				value={values.fullName}
				onChangeText={(v) => set("fullName", v)}
				error={error?.field("fullName")}
			/>
			<Field
				label={texts.phone}
				hint={texts.phoneHint}
				keyboardType="phone-pad"
				autoComplete="tel"
				value={values.phone}
				onChangeText={(v) => set("phone", v)}
				error={error?.field("phone")}
			/>
			<View style={styles.cities}>
				<Text style={styles.label}>{texts.city}</Text>
				<View style={styles.chips}>
					<Chip
						label={texts.preferNot}
						on={values.cityCode === ""}
						onPress={() => set("cityCode", "")}
					/>
					{cities.data?.map((city) => (
						<Chip
							key={city.code}
							label={city.name}
							on={values.cityCode === city.code.trim()}
							onPress={() => set("cityCode", city.code.trim())}
						/>
					))}
				</View>
				{error?.field("cityCode") && (
					<Text style={styles.error}>{error.field("cityCode")}</Text>
				)}
			</View>
			<Toggle
				label={texts.newsletterOptin}
				value={values.newsletter}
				onChange={(v) => set("newsletter", v)}
			/>
			{member && (
				<Toggle
					label={texts.photoOptin}
					value={values.photoTagOptIn}
					onChange={(v) => set("photoTagOptIn", v)}
				/>
			)}
			{save.isError && !error?.problem.errors && (
				<Text style={styles.error} accessibilityRole="alert">
					{errorMessage(save.error)}
				</Text>
			)}
			{saved && <Text style={styles.ok}>{texts.saved}</Text>}
			<Button
				label={texts.saveProfile}
				busy={save.isPending}
				onPress={confirmAndSave}
			/>
			<Button
				variant="link"
				label={texts.deleteMine}
				onPress={() => router.push("/delete-account")}
			/>
		</View>
	);
}

function Chip({
	label,
	on,
	onPress,
}: {
	label: string;
	on: boolean;
	onPress: () => void;
}) {
	return (
		<Pressable
			accessibilityRole="radio"
			accessibilityState={{ selected: on }}
			onPress={onPress}
			style={[styles.chip, on && styles.chipOn]}
		>
			<Text style={[styles.chipText, on && styles.chipTextOn]}>{label}</Text>
		</Pressable>
	);
}

const styles = StyleSheet.create({
	form: { gap: 16 },
	text: {
		color: colors.textSoft,
		fontFamily: "Figtree_400Regular",
		fontSize: 15,
	},
	strong: { color: colors.text, fontFamily: "Figtree_700Bold" },
	notice: {
		padding: 14,
		borderRadius: 16,
		backgroundColor: colors.surface,
		color: colors.amber,
		fontFamily: "Figtree_700Bold",
	},
	label: {
		color: colors.textSoft,
		fontFamily: "Figtree_700Bold",
		fontSize: 14,
	},
	cities: { gap: 8 },
	chips: { flexDirection: "row", flexWrap: "wrap", gap: 8 },
	chip: {
		minHeight: 44,
		justifyContent: "center",
		paddingHorizontal: 16,
		borderRadius: 999,
		borderWidth: 1,
		borderColor: colors.lineStrong,
	},
	chipOn: { backgroundColor: colors.amber, borderColor: colors.amber },
	chipText: { color: colors.text, fontFamily: "Figtree_700Bold", fontSize: 14 },
	chipTextOn: { color: colors.ink },
	ok: { color: colors.green, fontFamily: "Figtree_700Bold" },
	error: { color: colors.amber, fontFamily: "Figtree_700Bold", fontSize: 13 },
});
