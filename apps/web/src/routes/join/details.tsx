import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery } from "@tanstack/react-query";
import {
	createFileRoute,
	Link,
	Navigate,
	useLocation,
} from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import { HandNote } from "#/components/ui/HandNote";
import { PhoneInput } from "#/components/ui/PhoneInput";
import { Turnstile } from "#/components/ui/Turnstile";
import { externalLinks } from "#/config/links";
import { accountKey } from "#/features/account/useAccount";
import { useMe } from "#/features/admin/hooks/useMe";
import admin from "#/features/admin/ui/admin.module.css";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { Steps } from "#/features/membership/components/Steps";
import { Ticket } from "#/features/membership/components/Ticket";
import styles from "#/features/membership/membership.module.css";
import { isPlanId, type Plan, type PlanId } from "#/features/membership/plans";
import { usePlans } from "#/features/membership/usePlans";
import { ApiError, api, unwrap } from "#/lib/api";
import { joinPhone, splitPhone } from "#/lib/phone";
import { useLeaving } from "#/lib/use-leaving";

interface Search {
	ref?: string;
	tarifa?: PlanId;
	cancelado?: boolean;
}

export const Route = createFileRoute("/seja-socio/dados")({
	validateSearch: (search: Record<string, unknown>): Search => ({
		...(typeof search.ref === "string" ? { ref: search.ref } : {}),
		...(isPlanId(search.tarifa) ? { tarifa: search.tarifa } : {}),
		...(search.cancelado ? { cancelado: true } : {}),
	}),
	loader: () => unwrap(api.GET("/api/public/landing")),
	head: () => ({
		meta: [
			{ title: "Seus dados · Seja sócio · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: YourDetails,
});

function YourDetails() {
	const content = Route.useLoaderData();
	const { ref, tarifa } = Route.useSearch();
	const plans = usePlans();
	const plan = plans.data?.plans.find((p) => p.plan === tarifa);
	const me = useMe();
	const account = useQuery({
		queryKey: accountKey,
		queryFn: () => unwrap(api.GET("/api/conta")),
		enabled: Boolean(me.data),
	});
	// Logado, o formulário só aparece com o perfil em mãos: ele já nasce preenchido.
	const waiting = me.isPending || (Boolean(me.data) && account.isPending);

	// Sem tarifa (ou com uma que saiu de venda), volta para a escolha.
	if (plans.data && !plan)
		return <Navigate to="/seja-socio" search={{ ref }} replace />;

	return (
		<>
			<SiteHeader />
			<main className={styles.page}>
				<Steps current={2} />
				{(plans.isPending || waiting) && <Skeleton lines={8} />}
				{plans.isError && <LoadError query={plans} />}
				{me.data && account.isError && <LoadError query={account} />}
				{plans.data && plan && !waiting && !(me.data && account.isError) && (
					<DetailsForm
						key={account.data ? "conta" : "visitante"}
						account={me.data ? account.data : undefined}
						plan={plan}
						currency={plans.data.currency}
						available={plans.data.checkoutAvailable}
					/>
				)}
			</main>
			<SiteFooter external={externalLinks(content.settings)} />
		</>
	);
}

function DetailsForm({
	plan,
	currency,
	available,
	account,
}: {
	account: Schemas["GetAccountResponse"] | undefined;
	plan: Plan;
	currency: string;
	available: boolean;
}) {
	const content = Route.useLoaderData();
	const { ref, cancelado } = Route.useSearch();
	const [values, setValues] = useState({
		fullName: account?.fullName ?? "",
		email: account?.email ?? "",
		cityCode: account?.cityCode ?? "DUB",
		phone: joinPhone(splitPhone(account?.phone ?? "")),
		newsletter: false,
	});
	const set = <K extends keyof typeof values>(
		key: K,
		value: (typeof values)[K],
	) => setValues((v) => ({ ...v, [key]: value }));
	const [token, setToken] = useState("");
	const [attempt, setAttempt] = useState(0);
	const href = useLocation({ select: (location) => location.href });

	const [leaving, leaveTo] = useLeaving();
	const checkout = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/public/membership/checkout", {
					body: {
						...values,
						phone: values.phone || null,
						referralCode: ref ?? null,
						plan: plan.plan,
						turnstileToken: account ? null : token,
					},
				}),
			),
		onSuccess: ({ checkoutUrl }) => leaveTo(checkoutUrl),
		// O token do Turnstile só vale uma vez.
		onError: () => setAttempt((n) => n + 1),
		meta: { inlineError: true },
	});
	const error = checkout.error instanceof ApiError ? checkout.error : null;
	const busy = checkout.isPending || leaving;
	const yearly = plan.interval === "year";

	const submit = (event: FormEvent) => {
		event.preventDefault();
		checkout.mutate();
	};

	return (
		<form className={styles.checkout} onSubmit={submit}>
			<div className={styles.fields}>
				<div className={styles.intro}>
					<HandNote>falta pouco</HandNote>
					<h1 className={`${styles.title} ${styles.titleSmall}`}>
						Quem vai embarcar?
					</h1>
					<p className={styles.lead}>
						A carteirinha sai no seu nome, e é por este e-mail que você entra na
						área do sócio.
					</p>
				</div>
				{account ? (
					<Notice>
						Assinando com a conta <strong>{account.email}</strong>.
					</Notice>
				) : (
					<p className={styles.lead}>
						Já tem conta?{" "}
						<Link to="/entrar" search={{ voltar: href }}>
							Entre para assinar
						</Link>
						.
					</p>
				)}
				{cancelado && (
					<Notice>
						Pagamento cancelado. Seus dados não foram salvos; é só tentar de
						novo.
					</Notice>
				)}
				{!account?.fullName && (
					<Field label="Nome completo" error={error?.field("fullName")}>
						{(id, invalid) => (
							<input
								id={id}
								required
								autoComplete="name"
								placeholder="Como vai na carteirinha"
								className={inputClass(invalid)}
								value={values.fullName}
								onChange={(e) => set("fullName", e.target.value)}
							/>
						)}
					</Field>
				)}
				{!account && (
					<Field label="E-mail" error={error?.field("email")}>
						{(id, invalid) => (
							<input
								id={id}
								type="email"
								required
								autoComplete="email"
								placeholder="voce@exemplo.com"
								className={inputClass(invalid)}
								value={values.email}
								onChange={(e) => set("email", e.target.value)}
							/>
						)}
					</Field>
				)}
				<div className={styles.pair}>
					{!account?.cityCode && (
						<Field label="Cidade" error={error?.field("cityCode")}>
							{(id, invalid) => (
								<select
									id={id}
									className={selectClass(invalid)}
									value={values.cityCode}
									onChange={(e) => set("cityCode", e.target.value)}
								>
									{content.cities.map((city) => (
										<option key={city.code} value={city.code.trim()}>
											{city.name}
										</option>
									))}
								</select>
							)}
						</Field>
					)}
					{!account?.phone && (
						<Field label="Telefone (WhatsApp)" error={error?.field("phone")}>
							{(id, invalid) => (
								<PhoneInput
									id={id}
									required
									invalid={invalid}
									inputClassName={inputClass(invalid)}
									selectClassName={selectClass(false)}
									value={values.phone}
									onChange={(phone) => set("phone", phone)}
								/>
							)}
						</Field>
					)}
				</div>
				{!account?.newsletter && (
					<label className={admin.checkbox}>
						<input
							type="checkbox"
							checked={values.newsletter}
							onChange={(e) => set("newsletter", e.target.checked)}
						/>
						Quero receber novidades da torcida por e-mail
					</label>
				)}
				{ref && (
					<Notice tone="success">
						Você veio por indicação de um sócio. Bem-vindo à Massa!
					</Notice>
				)}
			</div>

			<Ticket plan={plan} currency={currency} referral={ref} />

			<div className={styles.pay}>
				{!available && (
					<Notice>
						O pagamento ainda não está configurado. Fale com a diretoria.
					</Notice>
				)}
				{!account && <Turnstile key={attempt} onToken={setToken} />}
				{error?.field("turnstileToken") && (
					<Notice tone="error">{error.field("turnstileToken")}</Notice>
				)}
				{error && !error.problem.errors && (
					<Notice tone="error">
						{error.summary}{" "}
						{!account && error.status === 409 && (
							<Link to="/entrar" search={{ voltar: href }}>
								Entrar
							</Link>
						)}
					</Notice>
				)}
				{error?.field("plan") && (
					<Notice tone="error">
						{error.field("plan")}{" "}
						<Link to="/seja-socio" search={{ ref }}>
							Escolher outra
						</Link>
					</Notice>
				)}
				<button
					type="submit"
					className={styles.continue}
					disabled={!available || busy || (!account && !token)}
					aria-busy={busy || undefined}
				>
					<BusyLabel busy={busy} busyLabel="Abrindo o pagamento…">
						Ir para o pagamento →
					</BusyLabel>
				</button>
				<p className={styles.fine}>
					Pagamento seguro pelo Stripe.{" "}
					{plan.includesKit ? "A adesão é cobrada só hoje; a " : "A "}
					{yearly ? "anuidade renova todo ano" : "mensalidade renova todo mês"}{" "}
					e você cancela quando quiser. Veja como cuidamos dos seus dados em{" "}
					<Link to="/privacidade">privacidade</Link>.
				</p>
			</div>
		</form>
	);
}
