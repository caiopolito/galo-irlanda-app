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
import { m } from "#/paraglide/messages.js";

interface Search {
	ref?: string;
	plan?: PlanId;
}

export const Route = createFileRoute("/join/")({
	validateSearch: (search: Record<string, unknown>): Search => ({
		...(typeof search.ref === "string" ? { ref: search.ref } : {}),
		...(isPlanId(search.plan) ? { plan: search.plan } : {}),
	}),
	loader: () => unwrap(api.GET("/api/public/landing")),
	head: () => ({
		meta: [
			{ title: m.join_page_title() },
			{
				name: "description",
				content: m.join_description(),
			},
		],
	}),
	component: ChooseFare,
});

function ChooseFare() {
	const content = Route.useLoaderData();
	const { ref, plan: asked } = Route.useSearch();
	const plans = usePlans();
	const [wanted, setWanted] = useState(asked);
	const data = plans.data;
	const selected = data && pickPlan(data.plans, wanted);

	return (
		<>
			<SiteHeader />
			<main className={styles.page}>
				<Steps current={1} />
				<section className={styles.intro}>
					<HandNote>{m.join_note()}</HandNote>
					<h1 className={styles.title}>{m.join_title()}</h1>
					<p className={styles.lead}>{m.join_lead()}</p>
				</section>

				{plans.isPending && <Skeleton lines={6} />}
				{plans.isError && <LoadError query={plans} />}
				{data && selected && (
					<>
						{!data.checkoutAvailable && <Notice>{m.payment_unset()}</Notice>}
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
								<small>{m.your_fare()}</small>
								<strong>
									{PLAN_NAMES[selected.plan]} ·{" "}
									{money(selected.recurringCents, data.currency)}
									{period(selected)}
								</strong>
							</output>
							<Link
								to="/join/details"
								search={{ plan: selected.plan, ref }}
								className={styles.continue}
							>
								{m.continue()}{" "}
								<span className={styles.long}>{m.to_details()}</span> →
							</Link>
						</div>
						<Comparison plans={data.plans} currency={data.currency} />
					</>
				)}

				<section className={styles.questions}>
					<div className={styles.question}>
						<h2>{m.q_cancel()}</h2>
						<p>{m.a_cancel()}</p>
					</div>
					<div className={styles.question}>
						<h2>{m.q_kit()}</h2>
						<p>
							{m.a_kit({
								contents: data?.kitContents ?? PLACEHOLDER.kitContents,
								delivery: data?.kitDeliveryInfo ?? PLACEHOLDER.kitDelivery,
							})}
						</p>
					</div>
					<div className={styles.question}>
						<h2>{m.q_safe()}</h2>
						<p>{m.a_safe()}</p>
					</div>
				</section>
			</main>
			<SiteFooter external={externalLinks(content.settings)} />
		</>
	);
}
