import { useRouter } from "@tanstack/react-router";
import { useEffect } from "react";
import { modernHref } from "#/lib/legacy-routes";
import { localePath } from "#/lib/locale";
import { deLocalizeUrl } from "#/paraglide/runtime.js";

/** A âncora não chega ao servidor: um link antigo como "/#partidas" é acertado no navegador. */
export function LegacyAnchor() {
	const router = useRouter();

	useEffect(() => {
		const { pathname, search, hash } = deLocalizeUrl(window.location.href);
		const target = modernHref(`${pathname}${search}${hash}`);
		if (target) router.history.replace(localePath(target));
	}, [router]);

	return null;
}
