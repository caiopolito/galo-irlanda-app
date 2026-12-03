import { useEffect, useState } from "react";

/**
 * Ida para um site de fora (Stripe, Google Wallet): o botão continua ocupado até a página trocar.
 * Se a pessoa voltar pelo navegador, a página sai do cache e o botão é liberado.
 */
export function useLeaving() {
	const [leaving, setLeaving] = useState(false);
	useEffect(() => {
		const restore = (event: PageTransitionEvent) => {
			if (event.persisted) setLeaving(false);
		};
		window.addEventListener("pageshow", restore);
		return () => window.removeEventListener("pageshow", restore);
	}, []);
	const leaveTo = (url: string) => {
		setLeaving(true);
		window.location.assign(url);
	};
	return [leaving, leaveTo] as const;
}
