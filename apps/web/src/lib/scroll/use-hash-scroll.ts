import { useEffect } from "react";

/** Quanto tempo seguir a seção enquanto os dados chegam e empurram a página. */
const SETTLE_MS = 2500;

/**
 * Abrir um link com âncora numa tela que só monta depois dos dados: o navegador já desistiu de rolar.
 * Rola quando `ready` e acompanha a seção por um instante; se a pessoa mexer, larga.
 */
export function useHashScroll(ready: boolean) {
	useEffect(() => {
		const id = window.location.hash.slice(1);
		if (!ready || !id) return;
		const follow = () => document.getElementById(id)?.scrollIntoView();
		const resize = new ResizeObserver(follow);
		const stop = () => resize.disconnect();
		const given = ["wheel", "touchstart", "keydown", "pointerdown"] as const;
		for (const event of given)
			window.addEventListener(event, stop, { once: true, passive: true });
		resize.observe(document.body);
		const timer = setTimeout(stop, SETTLE_MS);
		return () => {
			clearTimeout(timer);
			stop();
			for (const event of given) window.removeEventListener(event, stop);
		};
	}, [ready]);
}
