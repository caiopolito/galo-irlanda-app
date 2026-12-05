import { memberKeys } from "@galo/shared";
import { useMutation, useQuery } from "@tanstack/react-query";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { Logo } from "#/components/ui/Logo";
import { api, apiBaseUrl, unwrap } from "#/lib/api";
import { cx } from "#/lib/cx";
import { showToast } from "#/lib/feedback/toast-store";
import { getLocale, intlLocale } from "#/lib/locale";
import { useLeaving } from "#/lib/use-leaving";
import { m } from "#/paraglide/messages.js";
import styles from "../member.module.css";
import { WalletBadge, walletBadge } from "./WalletBadge";

/**
 * iPhone e iPad usam o Apple Wallet; os outros, o Google Wallet (ADRs 0017 e 0037). O iPad se apresenta
 * como Mac: o que denuncia é a tela de toque.
 */
const isApple = () =>
	typeof navigator !== "undefined" &&
	(/iPhone|iPad|iPod/.test(navigator.userAgent) ||
		(/Macintosh/.test(navigator.userAgent) && navigator.maxTouchPoints > 1));

/** Carteirinha em formato de cartão de embarque, com QR code de verificação. */
export function BoardingCard() {
	const card = useQuery({
		queryKey: memberKeys.card,
		queryFn: () => unwrap(api.GET("/api/member/card")),
	});
	// O link é um JWT assinado na hora: busca no clique e vai direto para o Google Wallet.
	const [leaving, leaveTo] = useLeaving();
	const googleWallet = useMutation({
		mutationFn: () => unwrap(api.GET("/api/member/card/google-wallet")),
		onSuccess: ({ url }) => leaveTo(url),
		meta: { inlineError: true },
	});
	const opening = googleWallet.isPending || leaving;
	if (!card.data)
		return (
			<div className={styles.card} style={{ minHeight: 260 }}>
				<div className={styles.cardMain}>
					{card.isError ? <LoadError query={card} /> : <Skeleton lines={6} />}
				</div>
			</div>
		);

	const { fullName, memberNumber, validUntil, isActive, qrSvg } = card.data;
	const apple = isApple();
	const walletReady = card.data.googleWallet && !apple;
	const appleReady = card.data.appleWallet && apple;
	// Já salvo (aviso do Google, ADR 0019): o botão continua abrindo o passe, mas sem chamar para adicionar.
	const walletLabel = card.data.googleWalletSaved
		? m.me_wallet_saved()
		: m.me_wallet_add();
	// Botões das carteiras são a arte oficial do Google e da Apple (docs/DESIGN.md).
	const googleBadge = walletBadge(
		card.data.googleWalletSaved ? "google-view" : "google-add",
	);
	const appleBadge = walletBadge("apple-add");
	const appleUrl = `${apiBaseUrl}/api/member/card/apple-wallet?ui-culture=${getLocale()}`;
	const valid = validUntil
		? new Date(validUntil).toLocaleDateString(intlLocale(), {
				timeZone: "Europe/Dublin",
			})
		: "—";

	return (
		<div
			id="card"
			style={{ display: "flex", flexDirection: "column", gap: 12 }}
		>
			<div className={styles.card}>
				<div className={styles.cardMain}>
					<div className={styles.cardTop}>
						<span className={styles.cardTitle}>
							<Logo size={34} decorative />
							{m.me_boarding_pass()}
						</span>
						{isActive ? (
							<span className={styles.activeChip}>{m.me_active()}</span>
						) : (
							<span className={styles.cardSeason}>
								{m.me_season({ year: new Date().getFullYear() })}
							</span>
						)}
					</div>
					<div className={styles.route}>
						<span className={styles.dub}>DUB</span>
						<svg
							width="56"
							height="20"
							viewBox="0 0 56 20"
							fill="none"
							aria-hidden="true"
						>
							<path
								d="M2 14c14-10 34-10 50-2"
								stroke="currentColor"
								strokeWidth="2"
								strokeLinecap="round"
								strokeDasharray="3 5"
							/>
							<path
								d="M46 7l6 5-7 3"
								stroke="currentColor"
								strokeWidth="2"
								strokeLinecap="round"
								strokeLinejoin="round"
							/>
						</svg>
						<span>CNF</span>
					</div>
					<dl className={styles.fields}>
						<div>
							<dt>{m.passenger()}</dt>
							<dd>{fullName}</dd>
						</div>
						<div>
							<dt>{m.me_number_short()}</dt>
							<dd>{String(memberNumber).padStart(4, "0")}</dd>
						</div>
						<div>
							<dt>{m.me_valid_until()}</dt>
							<dd>{isActive ? valid : m.me_pending()}</dd>
						</div>
						{card.data.interval && (
							<div>
								<dt>{m.me_plan()}</dt>
								<dd>
									{card.data.interval === "year"
										? m.plan_yearly()
										: m.plan_monthly()}
								</dd>
							</div>
						)}
					</dl>
				</div>
				<div className={styles.cardStub}>
					{/* Como imagem (data URL), o SVG não entra no DOM da página. */}
					<img
						className={styles.qr}
						src={`data:image/svg+xml;charset=utf-8,${encodeURIComponent(qrSvg)}`}
						alt={m.me_qr_alt()}
					/>
					<span>{m.me_show_at_pub()}</span>
				</div>
			</div>
			{/* O PDF acompanha o selo mostrado: mesma largura, altura e formato. */}
			<div
				className={cx(
					styles.actions,
					appleReady && appleBadge && styles.withAppleBadge,
					!appleReady && walletReady && googleBadge && styles.withGoogleBadge,
				)}
			>
				{appleReady ? (
					// O Safari abre o .pkpass e mostra "Adicionar"; o idioma do passe vai no endereço.
					<a
						href={appleUrl}
						className={
							appleBadge ? styles.wallet : `${styles.btn} ${styles.btnLight}`
						}
					>
						{appleBadge ? (
							<WalletBadge badge={appleBadge} label={m.me_apple_wallet_add()} />
						) : (
							m.me_apple_wallet_add()
						)}
					</a>
				) : walletReady && googleBadge ? (
					<button
						type="button"
						className={styles.wallet}
						disabled={opening}
						aria-busy={opening || undefined}
						onClick={() => googleWallet.mutate()}
					>
						<WalletBadge badge={googleBadge} label={walletLabel} />
					</button>
				) : (
					<button
						type="button"
						className={`${styles.btn} ${styles.btnLight}`}
						disabled
						title={m.me_soon()}
					>
						{m.me_wallet_soon()}
					</button>
				)}
				<a
					// Download não leva o Accept-Language do site: o idioma vai no endereço.
					href={`${apiBaseUrl}/api/member/card.pdf?ui-culture=${getLocale()}`}
					className={cx(styles.btn, styles.pdf)}
					onClick={() => showToast("info", m.me_pdf_toast())}
				>
					{m.me_download_pdf()}
				</a>
			</div>
			{opening && <output className={styles.muted}>{m.me_opening()}</output>}
			{googleWallet.isError && (
				<span className={styles.muted}>{m.me_wallet_failed()}</span>
			)}
		</div>
	);
}
