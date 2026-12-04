import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link, Navigate } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import { HandNote } from "#/components/ui/HandNote";
import { PhoneInput } from "#/components/ui/PhoneInput";
import { externalLinks } from "#/config/links";
import { Field, inputClass, selectClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { Steps } from "#/features/membership/components/Steps";
import { Ticket } from "#/features/membership/components/Ticket";
import styles from "#/features/membership/membership.module.css";
import { isPlanId, type Plan, type PlanId } from "#/features/membership/plans";
import { usePlans } from "#/features/membership/usePlans";
import { ApiError, api, unwrap } from "#/lib/api";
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

	// Sem tarifa (ou com uma que saiu de venda), volta para a escolha.
	if (plans.data && !plan)
		return <Navigate to="/seja-socio" search={{ ref }} replace />;

	return (
		<>
			<SiteHeader external={externalLinks(content.settings)} />
			<main className={styles.page}>
				<Steps current={2} />
				{plans.isPending && <Skeleton lines={8} />}
				{plans.isError && <LoadError query={plans} />}
				{plans.data && plan && (
					<DetailsForm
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
}: {
	plan: Plan;
	currency: string;
	available: boolean;
}) {
	const content = Route.useLoaderData();
	const { ref, cancelado } = Route.useSearch();
	const [values, setValues] = useState({
		fullName: "",
		email: "",
		cityCode: "DUB",
		phone: "",
	});
	const set = (key: keyof typeof values, value: string) =>
		setValues((v) => ({ ...v, [key]: value }));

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
					},
				}),
			),
		onSuccess: ({ checkoutUrl }) => leaveTo(checkoutUrl),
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
				{cancelado && (
					<Notice>
						Pagamento cancelado. Seus dados não foram salvos; é só tentar de
						novo.
					</Notice>
				)}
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
				<div className={styles.pair}>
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
					<Field label="WhatsApp (opcional)" error={error?.field("phone")}>
						{(id, invalid) => (
							<PhoneInput
								id={id}
								invalid={invalid}
								inputClassName={inputClass(invalid)}
								selectClassName={selectClass(false)}
								value={values.phone}
								onChange={(phone) => set("phone", phone)}
							/>
						)}
					</Field>
				</div>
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
				{error && !error.problem.errors && (
					<Notice tone="error">{error.summary}</Notice>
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
					disabled={!available || busy}
					aria-busy={busy || undefined}
				>
					<BusyLabel busy={busy} busyLabel="Abrindo o pagamento…">
						Ir para o pagamento →
					</BusyLabel>
				</button>
				<p className={styles.fine}>
					Pagamento seguro pelo Stripe.{" "}
					{plan.includesKit && "A adesão é cobrada só hoje; "}
					{yearly
						? "a anuidade renova todo ano"
						: "a mensalidade renova todo mês"}{" "}
					e você cancela quando quiser. Veja como cuidamos dos seus dados em{" "}
					<Link to="/privacidade">privacidade</Link>.
				</p>
			</div>
		</form>
	);
}
