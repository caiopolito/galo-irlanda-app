import { useRouter } from "@tanstack/react-router";
import { useEffect, useRef } from "react";
import { PageLoader } from "#/components/feedback/PageLoader";
import { localePath } from "#/lib/locale";

/**
 * Troca de endereço uma única vez. O `<Navigate>` navega de novo a cada renderização: junto de quem
 * observa o endereço, isso vira um laço que trava a página.
 */
export function RedirectOnce({ to }: { to: () => string }) {
	const router = useRouter();
	const target = useRef(to);
	const done = useRef(false);

	useEffect(() => {
		if (done.current) return;
		done.current = true;
		router.history.replace(localePath(target.current()));
	}, [router]);

	return <PageLoader />;
}
