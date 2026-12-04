import { useRouter } from "@tanstack/react-router";
import { useEffect } from "react";
import { modernHref } from "#/lib/legacy-routes";

/** A âncora não chega ao servidor: um link antigo como "/#partidas" é acertado no navegador. */
export function LegacyAnchor() {
	const router = useRouter();

	useEffect(() => {
		const { pathname, search, hash } = window.location;
		const target = modernHref(`${pathname}${search}${hash}`);
		if (target) router.history.replace(target);
	}, [router]);

	return null;
}
