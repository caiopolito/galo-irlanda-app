import { useQuery } from "@tanstack/react-query";
import { type ReactNode, useState } from "react";
import appleLogo from "#/assets/sign-in/apple-logo.png";
import googleLogo from "#/assets/sign-in/google-g.png";
import { Skeleton } from "#/components/feedback/Skeleton";
import { api, unwrap } from "#/lib/api";
import { getLocale } from "#/lib/locale";
import { type SignInProvider, signInStartUrl } from "#/lib/sign-in-url";
import { useLeaving } from "#/lib/use-leaving";
import { m } from "#/paraglide/messages.js";
import styles from "./SocialSignIn.module.css";

// Em desenvolvimento a volta do provedor vai direto para a API: o proxy do Vite só cobre "/api".
const API_ORIGIN = import.meta.env.VITE_API_URL ?? "http://localhost:5137";

/**
 * Entrada com Google e Apple na frente; o e-mail (`children`) fica atrás de "Outras opções" (ADR 0039).
 * Sem nenhum provedor ligado, ou sem resposta da API, o e-mail aparece direto: ninguém fica sem caminho.
 */
export function SocialSignIn({
	returnTo,
	startOpen = false,
	children,
}: {
	returnTo: string | undefined;
	/** Já abre o e-mail: quando o provedor mandou a pessoa usar o link. */
	startOpen?: boolean;
	children: ReactNode;
}) {
	const providers = useQuery({
		queryKey: ["sign-in-providers"],
		queryFn: () => unwrap(api.GET("/api/auth/providers")),
		staleTime: Number.POSITIVE_INFINITY,
		retry: 1,
	});
	const [leaving, leaveTo] = useLeaving();
	const [open, setOpen] = useState(startOpen);
	const go = (provider: SignInProvider) =>
		leaveTo(signInStartUrl(API_ORIGIN, provider, getLocale(), returnTo));

	if (providers.isPending) return <Skeleton lines={3} />;
	const { google, apple } = providers.data ?? {};
	if (!google && !apple) return children;

	return (
		<div className={styles.options}>
			{google && (
				<button
					type="button"
					className={styles.provider}
					disabled={leaving}
					onClick={() => go("google")}
				>
					<span className={styles.content}>
						<span className={styles.icon}>
							<img className={styles.googleLogo} src={googleLogo} alt="" />
						</span>
						{m.signin_google()}
					</span>
				</button>
			)}
			{apple && (
				<button
					type="button"
					className={styles.provider}
					disabled={leaving}
					onClick={() => go("apple")}
				>
					<span className={styles.content}>
						<span className={styles.icon}>
							<img className={styles.appleLogo} src={appleLogo} alt="" />
						</span>
						{m.signin_apple()}
					</span>
				</button>
			)}
			{open ? (
				children
			) : (
				<button
					type="button"
					className={styles.other}
					onClick={() => setOpen(true)}
				>
					{m.signin_other()}
				</button>
			)}
		</div>
	);
}
