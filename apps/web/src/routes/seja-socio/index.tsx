import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import { HandNote } from "#/components/ui/HandNote";
import { externalLinks } from "#/config/links";
import { Notice } from "#/features/admin/ui/Notice";
import { Comparison } from "#/features/membership/components/Comparison";
import { FareCards } from "#/features/membership/components/FareCards";
import { Steps } from "#/features/membership/components/Steps";
import styles from "#/features/membership/membership.module.css";
import {
	isPlanId,
	money,
	PLACEHOLDER,
	PLAN_NAMES,
	type PlanId,
	period,
	pickPlan,
} from "#/features/membership/plans";
import { usePlans } from "#/features/membership/usePlans";
import { api, unwrap } from "#/lib/api";

interface Search {
	ref?: string;
	tarifa?: PlanId;
}

export const Route = createFileRoute("/seja-socio/")({
	validateSearch: (search: Record<string, unknown>): Search => ({
		...(typeof search.ref === "string" ? { ref: search.ref } : {}),
		...(isPlanId(search.tarifa) ? { tarifa: search.tarifa } : {}),
	}),
	loader: () => unwrap(api.GET("/api/public/landing")),
	head: () => ({
		meta: [
			{ title: "Seja sócio · Galo Irlanda" },
			{
				name: "description",
				content:
					"Vire sócio da torcida de atleticanos na Irlanda: escolha a tarifa mensal ou anual.",
			},
		],
	}),
	component: ChooseFare,
});

function ChooseFare() {
	const content = Route.useLoaderData();
	const { ref, tarifa } = Route.useSearch();
	const plans = usePlans();
	const [wanted, setWanted] = useState(tarifa);
	const data = plans.data;
	const selected = data && pickPlan(data.plans, wanted);

	return (
		<>
			<SiteHeader external={externalLinks(content.settings)} />
			<main className={styles.page}>
				<Steps current={1} />
				<section className={styles.intro}>
					<HandNote>sem taxa de bagagem</HandNote>
					<h1 className={styles.title}>Escolha sua tarifa.</h1>
					<p className={styles.lead}>
						Toda tarifa embarca com carteirinha, desconto nos pubs parceiros e
						voto na torcida. Escolha o jeito de pagar, mensal ou anual, e se
						quer levar o kit de boas-vindas.
					</p>
				</section>

				{plans.isPending && <Skeleton lines={6} />}
				{plans.isError && <LoadError query={plans} />}
				{data && selected && (
					<>
						{!data.checkoutAvailable && (
							<Notice>
								O pagamento ainda não está configurado. Fale com a diretoria.
							</Notice>
						)}
						<FareCards
							plans={data.plans}
							currency={data.currency}
							selected={selected.plan}
							onSelect={setWanted}
							kitContents={data.kitContents}
							kitDelivery={data.kitDeliveryInfo}
						/>
						<div className={styles.summary}>
							<output className={styles.summaryText}>
								<small>Sua tarifa</small>
								<strong>
									{PLAN_NAMES[selected.plan]} ·{" "}
									{money(selected.recurringCents, data.currency)}
									{period(selected)}
								</strong>
							</output>
							<Link
								to="/seja-socio/dados"
								search={{ tarifa: selected.plan, ref }}
								className={styles.continue}
							>
								Continuar <span className={styles.long}>para seus dados</span> →
							</Link>
						</div>
						<Comparison plans={data.plans} currency={data.currency} />
					</>
				)}

				<section className={styles.questions}>
					<div className={styles.question}>
						<h2>Posso cancelar?</h2>
						<p>
							Quando quiser, na área do sócio, pelo portal do Stripe. A
							carteirinha vale até o fim do período pago.
						</p>
					</div>
					<div className={styles.question}>
						<h2>O que vem no kit?</h2>
						<p>
							{data?.kitContents ?? PLACEHOLDER.kitContents} —{" "}
							{data?.kitDeliveryInfo ?? PLACEHOLDER.kitDelivery}. O kit é uma
							adesão paga uma vez só, na Mensal ou na Anual; depois segue a
							cobrança normal.
						</p>
					</div>
					<div className={styles.question}>
						<h2>O pagamento é seguro?</h2>
						<p>
							O cartão é digitado no Stripe. Os dados do cartão nunca passam
							pelo site da torcida.
						</p>
					</div>
				</section>
			</main>
			<SiteFooter external={externalLinks(content.settings)} />
		</>
	);
}
