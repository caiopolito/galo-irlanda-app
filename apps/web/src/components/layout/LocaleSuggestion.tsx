import { useLocation } from "@tanstack/react-router";
import { useEffect, useState } from "react";
import { useChooseLocale } from "#/features/account/useChooseLocale";
import {
	chosenLocale,
	getLocale,
	localePath,
	rememberLocale,
	shouldSuggestEnglish,
} from "#/lib/locale";
import styles from "./LocaleSuggestion.module.css";

/** "Read in English?" para quem navega em outro idioma. Nunca redireciona sozinho (ADR 0031). */
export function LocaleSuggestion() {
	const href = useLocation({ select: (location) => location.href });
	const [show, setShow] = useState(false);
	const choose = useChooseLocale();

	useEffect(() => {
		setShow(
			shouldSuggestEnglish(getLocale(), navigator.languages, chosenLocale()),
		);
	}, []);

	if (!show) return null;

	// Em inglês de propósito: é para quem não lê português.
	return (
		<aside className={styles.bar} lang="en" aria-label="Language">
			<span>Prefer reading in English?</span>
			<a
				className={styles.yes}
				href={localePath(href, "en")}
				onClick={(event) => choose(event, "en")}
			>
				Switch to English
			</a>
			<button
				type="button"
				className={styles.no}
				onClick={() => {
					rememberLocale("pt-BR");
					setShow(false);
				}}
			>
				No, thanks
			</button>
		</aside>
	);
}
