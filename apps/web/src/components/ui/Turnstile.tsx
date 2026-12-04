import { useEffect, useRef, useState } from "react";
import { Notice } from "#/features/admin/ui/Notice";
import { getLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";

/** Chave pública do widget. Em desenvolvimento, a de teste da Cloudflare, que sempre passa. */
const SITE_KEY: string =
	import.meta.env.VITE_TURNSTILE_SITE_KEY ||
	(import.meta.env.DEV ? "1x00000000000000000000AA" : "");
const SCRIPT =
	"https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";

interface TurnstileApi {
	render: (element: HTMLElement, options: Record<string, unknown>) => string;
	remove: (widgetId: string) => void;
}

declare global {
	interface Window {
		turnstile?: TurnstileApi;
	}
}

let loading: Promise<TurnstileApi> | null = null;

function load() {
	loading ??= new Promise<TurnstileApi>((resolve, reject) => {
		if (window.turnstile) return resolve(window.turnstile);
		const script = document.createElement("script");
		script.src = SCRIPT;
		script.async = true;
		script.onload = () =>
			window.turnstile ? resolve(window.turnstile) : reject(new Error());
		script.onerror = () => {
			script.remove();
			loading = null; // a próxima tentativa baixa de novo
			reject(new Error());
		};
		document.head.append(script);
	});
	return loading;
}

/**
 * "Você é gente?" da Cloudflare. Entrega o token (vazio quando vence). Cada token vale um envio:
 * troque a `key` para pedir outro depois de um erro.
 */
export function Turnstile({ onToken }: { onToken: (token: string) => void }) {
	const box = useRef<HTMLDivElement>(null);
	const notify = useRef(onToken);
	notify.current = onToken;
	const [failed, setFailed] = useState(false);

	useEffect(() => {
		if (!SITE_KEY) return;
		let widget: string | undefined;
		let gone = false;
		notify.current("");
		load()
			.then((turnstile) => {
				if (gone || !box.current) return;
				widget = turnstile.render(box.current, {
					sitekey: SITE_KEY,
					theme: "dark",
					language: getLocale() === "en" ? "en" : "pt-br",
					callback: (token: string) => notify.current(token),
					"expired-callback": () => notify.current(""),
					"error-callback": () => notify.current(""),
				});
			})
			.catch(() => !gone && setFailed(true));
		return () => {
			gone = true;
			if (widget) window.turnstile?.remove(widget);
		};
	}, []);

	if (!SITE_KEY || failed)
		return <Notice tone="error">{m.turnstile_failed()}</Notice>;
	return <div ref={box} style={{ minHeight: 65 }} />;
}
