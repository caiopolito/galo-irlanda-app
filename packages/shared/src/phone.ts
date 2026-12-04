import {
	type CountryCode,
	getCountries,
	getCountryCallingCode,
	parsePhoneNumberFromString,
	validatePhoneNumberLength,
} from "libphonenumber-js";
import { intlLocale } from "./locale";

export type { CountryCode };

export const DEFAULT_COUNTRY: CountryCode = "IE";
/** No topo da lista: de onde é a maior parte da torcida. */
const PINNED: readonly CountryCode[] = ["IE", "BR", "GB"];

export interface PhoneParts {
	country: CountryCode;
	/** Só os dígitos, sem o código do país. */
	digits: string;
}

export const onlyDigits = (value: string) => value.replace(/\D/g, "");

/** Separa um telefone guardado ou colado. Sem "+", vale como número da Irlanda. */
export function splitPhone(value: string): PhoneParts {
	const parsed = parsePhoneNumberFromString(value, DEFAULT_COUNTRY);
	if (parsed) {
		const country =
			parsed.country ??
			getCountries().find(
				(c) => getCountryCallingCode(c) === parsed.countryCallingCode,
			);
		if (country) return { country, digits: parsed.nationalNumber };
	}
	// "+353 " sozinho, ou algo curto demais para interpretar.
	const digits = onlyDigits(value.replace(/^\s*\+\d{1,3}\s*/, ""));
	return { country: DEFAULT_COUNTRY, digits };
}

/** O número no formato internacional (E.164, "+353851234567"); vazio sem dígitos. */
export function joinPhone({ country, digits }: PhoneParts) {
	if (!digits) return "";
	// A biblioteca tira o zero de discagem nacional ("085…" vira "+35385…").
	return (
		parsePhoneNumberFromString(digits, country)?.number ??
		`+${getCountryCallingCode(country)}${digits}`
	);
}

export type PhoneLengthProblem = "too_long" | "too_short" | "bad_length";

/**
 * O que há de errado com a quantidade de dígitos para o país; `null` se estiver certa ou vazio.
 * Cada app transforma o código em texto no seu idioma.
 */
export function phoneLengthProblem({
	country,
	digits,
}: PhoneParts): PhoneLengthProblem | null {
	if (!digits) return null;
	switch (validatePhoneNumberLength(digits, country)) {
		case undefined:
			return null;
		case "TOO_LONG":
			return "too_long";
		case "TOO_SHORT":
		case "NOT_A_NUMBER":
			return "too_short";
		default:
			return "bad_length";
	}
}

/** A bandeira como emoji (as duas letras do país). No Windows, que não desenha bandeiras, aparecem as letras. */
export const flag = (country: CountryCode) =>
	String.fromCodePoint(
		...[...country].map((letter) => 0x1f1e6 + letter.charCodeAt(0) - 65),
	);

export function countryOptions() {
	const names = new Intl.DisplayNames([intlLocale()], { type: "region" });
	const name = (country: CountryCode) => names.of(country) ?? country;
	// Só bandeira e código na lista; o nome fica na dica, e a ordem segue o nome.
	const option = (country: CountryCode) => ({
		country,
		name: name(country),
		label: `${flag(country)} +${getCountryCallingCode(country)}`,
	});
	const others = getCountries()
		.filter((c) => !PINNED.includes(c))
		.sort((a, b) => name(a).localeCompare(name(b), intlLocale()))
		.map(option);
	return { pinned: PINNED.map(option), others };
}
