// Regras de telefone moram em @galo/shared (ADR 0034); aqui só o texto no idioma da tela.
import { type PhoneParts, phoneLengthProblem } from "@galo/shared";
import { m } from "#/paraglide/messages.js";
import "./locale";

export {
	type CountryCode,
	countryOptions,
	DEFAULT_COUNTRY,
	flag,
	joinPhone,
	onlyDigits,
	type PhoneParts,
	splitPhone,
} from "@galo/shared";

/** O que há de errado com a quantidade de dígitos para o país; `null` se estiver certa ou vazio. */
export function phoneProblem(parts: PhoneParts) {
	switch (phoneLengthProblem(parts)) {
		case null:
			return null;
		case "too_long":
			return m.phone_too_long();
		case "too_short":
			return m.phone_too_short();
		default:
			return m.phone_bad_length();
	}
}
