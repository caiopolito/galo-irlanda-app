import { useEffect, useState } from "react";
import { activeSection } from "./active-section";

/**
 * Acompanha a rolagem: devolve a seção em que a pessoa está (`null` no topo). `undefined` quando
 * desligado (fora da página das seções). `ids` vem na ordem da página e deve ser uma constante.
 */
export function useActiveSection(
	ids: readonly string[],
	preferred: string | undefined,
	enabled: boolean,
) {
	const [current, setCurrent] = useState<string | null>(null);

	useEffect(() => {
		if (!enabled) return;
		let frame = 0;
		const read = () => {
			frame = 0;
			const sections = ids.flatMap((id) => {
				const element = document.getElementById(id);
				if (!element) return [];
				const box = element.getBoundingClientRect();
				return [
					{
						id,
						top: box.top + window.scrollY,
						height: box.height,
						offset: Number.parseFloat(
							getComputedStyle(element).scrollMarginTop,
						),
					},
				];
			});
			setCurrent(
				activeSection(
					sections,
					{
						scrollY: window.scrollY,
						maxScroll:
							document.documentElement.scrollHeight - window.innerHeight,
						viewportHeight: window.innerHeight,
					},
					preferred,
				),
			);
		};
		const schedule = () => {
			frame ||= requestAnimationFrame(read);
		};
		// Os dados chegam depois e mudam a altura das seções.
		const resize = new ResizeObserver(schedule);
		resize.observe(document.body);
		window.addEventListener("scroll", schedule, { passive: true });
		window.addEventListener("resize", schedule);
		schedule();
		return () => {
			cancelAnimationFrame(frame);
			resize.disconnect();
			window.removeEventListener("scroll", schedule);
			window.removeEventListener("resize", schedule);
		};
	}, [ids, preferred, enabled]);

	return enabled ? current : undefined;
}
