import { useMutation, useQuery } from "@tanstack/react-query";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { Logo } from "#/components/ui/Logo";
import { api, apiBaseUrl, unwrap } from "#/lib/api";
import { showToast } from "#/lib/feedback/toast-store";
import { useLeaving } from "#/lib/use-leaving";
import styles from "../member.module.css";
import { memberKeys } from "../useMember";

/** O Google Wallet não existe no iPhone; lá o botão espera o Apple Wallet (ADR 0011). */
const isApple = () =>
	typeof navigator !== "undefined" &&
	/iPhone|iPad|iPod/.test(navigator.userAgent);

/** Carteirinha em formato de cartão de embarque, com QR code de verificação. */
export function BoardingCard() {
	const card = useQuery({
		queryKey: memberKeys.card,
		queryFn: () => unwrap(api.GET("/api/socio/card")),
	});
	// O link é um JWT assinado na hora: busca no clique e vai direto para o Google Wallet.
	const [leaving, leaveTo] = useLeaving();
	const googleWallet = useMutation({
		mutationFn: () => unwrap(api.GET("/api/socio/card/google-wallet")),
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
	const walletReady = card.data.googleWallet && !isApple();
	// Já salvo (aviso do Google, ADR 0019): o botão continua abrindo o passe, mas sem chamar para adicionar.
	const walletLabel = card.data.googleWalletSaved
		? "✓ Na sua Carteira do Google"
		: "Adicionar ao Google Wallet";
	const walletClass = card.data.googleWalletSaved
		? styles.btn
		: `${styles.btn} ${styles.btnLight}`;
	const valid = validUntil
		? new Date(validUntil).toLocaleDateString("pt-BR", {
				timeZone: "Europe/Dublin",
			})
		: "—";

	return (
		<div
			id="carteirinha"
			style={{ display: "flex", flexDirection: "column", gap: 12 }}
		>
			<div className={styles.card}>
				<div className={styles.cardMain}>
					<div className={styles.cardTop}>
						<span className={styles.cardTitle}>
							<Logo size={34} decorative />
							Cartão de embarque
						</span>
						{isActive ? (
							<span className={styles.activeChip}>SÓCIO ATIVO</span>
						) : (
							<span className={styles.cardSeason}>
								TEMPORADA {new Date().getFullYear()}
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
							<dt>Passageiro</dt>
							<dd>{fullName}</dd>
						</div>
						<div>
							<dt>Nº</dt>
							<dd>{String(memberNumber).padStart(4, "0")}</dd>
						</div>
						<div>
							<dt>Válido até</dt>
							<dd>{isActive ? valid : "Pendente"}</dd>
						</div>
						{card.data.interval && (
							<div>
								<dt>Tarifa</dt>
								<dd>{card.data.interval === "year" ? "Anual" : "Mensal"}</dd>
							</div>
						)}
					</dl>
				</div>
				<div className={styles.cardStub}>
					{/* Como imagem (data URL), o SVG não entra no DOM da página. */}
					<img
						className={styles.qr}
						src={`data:image/svg+xml;charset=utf-8,${encodeURIComponent(qrSvg)}`}
						alt="QR code da carteirinha"
					/>
					<span>Mostre no pub parceiro pra ganhar o desconto de sócio.</span>
				</div>
			</div>
			<div className={styles.actions}>
				{walletReady ? (
					<button
						type="button"
						className={walletClass}
						disabled={opening}
						aria-busy={opening || undefined}
						onClick={() => googleWallet.mutate()}
					>
						<BusyLabel busy={opening} busyLabel="Abrindo…">
							{walletLabel}
						</BusyLabel>
					</button>
				) : (
					<button
						type="button"
						className={`${styles.btn} ${styles.btnLight}`}
						disabled
						title="Em breve"
					>
						Adicionar à Wallet (em breve)
					</button>
				)}
				<a
					href={`${apiBaseUrl}/api/socio/card.pdf`}
					className={styles.btn}
					onClick={() => showToast("info", "Gerando seu PDF, já já ele baixa.")}
				>
					Baixar PDF
				</a>
			</div>
			{googleWallet.isError && (
				<span className={styles.muted}>
					Não deu pra abrir o Google Wallet agora. Baixe o PDF por enquanto.
				</span>
			)}
		</div>
	);
}
