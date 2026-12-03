import { useEffect, useState } from "react";

/** `true` só depois de `active` durar `ms`: evita piscar carregamento em resposta rápida. */
export function useDelayed(active: boolean, ms: number) {
	const [elapsed, setElapsed] = useState(false);
	useEffect(() => {
		if (!active) {
			setElapsed(false);
			return;
		}
		const timer = setTimeout(() => setElapsed(true), ms);
		return () => clearTimeout(timer);
	}, [active, ms]);
	return active && elapsed;
}
