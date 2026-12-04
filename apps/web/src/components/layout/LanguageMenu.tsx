import { useLocation } from "@tanstack/react-router";
import { useEffect, useId, useRef, useState } from "react";
import { useChooseLocale } from "#/features/account/useChooseLocale";
import { useMe } from "#/features/admin/hooks/useMe";
import { cx } from "#/lib/cx";
import { getLocale, type Locale, localePath } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";
import styles from "./LanguageMenu.module.css";

/** Cada idioma escrito nele mesmo, para quem não lê o atual achar o seu. */
const LANGUAGES: { locale: Locale; short: string; name: string }[] = [
	{ locale: "pt-BR", short: "PT", name: "Português (Brasil)" },
	{ locale: "en", short: "EN", name: "English" },
];

interface LanguageMenuProps {
	/** Para onde a lista se alinha: `start` quando o botão está na borda esquerda. */
	align?: "start" | "end";
}

/** As opções de idioma, como itens de lista. Escolher recarrega a mesma página no endereço do idioma. */
export function LanguageLinks({
	itemClassName,
	onPick,
}: {
	itemClassName: string;
	onPick?: () => void;
}) {
	const href = useLocation({ select: (location) => location.href });
	const locale = getLocale();
	const choose = useChooseLocale();

	return LANGUAGES.map((language) => {
		const selected = language.locale === locale;
		return (
			<li key={language.locale}>
				<a
					className={itemClassName}
					href={localePath(href, language.locale)}
					hrefLang={language.locale}
					lang={language.locale}
					aria-current={selected ? "true" : undefined}
					onClick={(event) => {
						choose(event, language.locale);
						onPick?.();
					}}
				>
					{language.name}
					{selected && <span aria-hidden="true">✓</span>}
				</a>
			</li>
		);
	});
}

/** Só para quem não está logado: quem está acha o idioma no menu da conta. */
export function VisitorLanguageMenu(props: LanguageMenuProps) {
	const me = useMe();
	return me.data ? null : <LanguageMenu {...props} />;
}

/** Lista de idiomas. Escolher recarrega a mesma página no endereço daquele idioma. */
export function LanguageMenu({ align = "end" }: LanguageMenuProps) {
	const [open, setOpen] = useState(false);
	const root = useRef<HTMLDivElement>(null);
	const toggle = useRef<HTMLButtonElement>(null);
	const panelId = useId();
	const locale = getLocale();
	const current = LANGUAGES.find((l) => l.locale === locale) ?? LANGUAGES[0];

	useEffect(() => {
		if (!open) return;
		const outside = (event: PointerEvent) => {
			if (!root.current?.contains(event.target as Node)) setOpen(false);
		};
		const onKey = (event: KeyboardEvent) => {
			if (event.key !== "Escape") return;
			setOpen(false);
			toggle.current?.focus();
		};
		document.addEventListener("pointerdown", outside);
		document.addEventListener("keydown", onKey);
		return () => {
			document.removeEventListener("pointerdown", outside);
			document.removeEventListener("keydown", onKey);
		};
	}, [open]);

	return (
		<div ref={root} className={styles.root}>
			<button
				ref={toggle}
				type="button"
				className={styles.toggle}
				aria-expanded={open}
				aria-controls={panelId}
				aria-label={m.language_menu({ name: current.name })}
				onClick={() => setOpen((value) => !value)}
			>
				{current.short}
				<span className={styles.caret} aria-hidden="true">
					▾
				</span>
			</button>
			<ul
				id={panelId}
				className={cx(styles.panel, align === "start" && styles.start)}
				hidden={!open}
			>
				<LanguageLinks
					itemClassName={styles.item}
					onPick={() => setOpen(false)}
				/>
			</ul>
		</div>
	);
}
