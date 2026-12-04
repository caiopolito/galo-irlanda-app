import { useRouter } from "@tanstack/react-router";
import { returnFrom, withReturn } from "#/lib/return-path";
import { RedirectOnce } from "./RedirectOnce";

/** Manda para o /entrar lembrando de onde a pessoa veio. */
export function SignInRedirect() {
	const router = useRouter();
	return (
		<RedirectOnce
			to={() => {
				// Lido sem observar: durante a navegação o endereço já vira o /entrar.
				const { pathname, href } = router.state.location;
				return withReturn("/sign-in", returnFrom(pathname, href));
			}}
		/>
	);
}
