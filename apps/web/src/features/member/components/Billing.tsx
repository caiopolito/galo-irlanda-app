import { memberKeys } from "@galo/shared";
import { useMutation, useQuery } from "@tanstack/react-query";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { api, unwrap } from "#/lib/api";
import { intlLocale } from "#/lib/locale";
import { formatMoney } from "#/lib/money";
import { useLeaving } from "#/lib/use-leaving";
import { m } from "#/paraglide/messages.js";
import styles from "../member.module.css";

const STATUS: Record<string, () => string> = {
	past_due: m.me_past_due,
	unpaid: m.me_unpaid,
	canceled: m.me_canceled,
	incomplete: m.me_incomplete,
	none: m.me_no_subscription,
};

function month(iso: string) {
	const label = new Intl.DateTimeFormat(intlLocale(), {
		month: "long",
		year: "numeric",
		timeZone: "Europe/Dublin",
	}).format(new Date(iso));
	return label.charAt(0).toUpperCase() + label.slice(1);
}

/** Uma frase inteira por caso: a ordem das palavras muda de um idioma para o outro. */
function periodEnd(ends: boolean, date: string, card?: string | null) {
	if (card)
		return ends
			? m.me_ends_on_card({ date, card })
			: m.me_next_charge_card({ date, card });
	return ends ? m.me_ends_on({ date }) : m.me_next_charge({ date });
}

export function Billing() {
	const billing = useQuery({
		queryKey: memberKeys.billing,
		queryFn: () => unwrap(api.GET("/api/member/billing")),
	});
	const [leaving, leaveTo] = useLeaving();
	const portal = useMutation({
		mutationFn: () => unwrap(api.POST("/api/member/billing/portal")),
		onSuccess: ({ url }) => leaveTo(url),
		meta: { inlineError: true },
	});
	const data = billing.data;
	const membership = data?.membership;
	const yearly = membership?.interval === "year";
	// Assinada dentro do app do iPhone (ADR 0044): quem cobra e cancela é a Apple.
	const apple = data?.store === "apple";
	const day = (iso: string) =>
		new Date(iso).toLocaleDateString(intlLocale(), {
			timeZone: "Europe/Dublin",
		});

	return (
		<section id="billing" className={styles.panel}>
			<div className={styles.sectionHead}>
				<h2 className={styles.h2}>
					{yearly ? m.me_fee_yearly() : m.me_fee_monthly()}
				</h2>
				{data?.feeCents != null && (
					<span className={styles.amount}>
						{formatMoney(data.feeCents, data.currency)}
						<small>{yearly ? m.per_year() : m.per_month()}</small>
					</span>
				)}
			</div>
			{billing.isPending && <Skeleton />}
			{billing.isError && <LoadError query={billing} />}
			{membership && !membership.isActive && (
				<p className={styles.text}>
					{STATUS[membership.status]?.() ?? membership.status}
				</p>
			)}
			{membership?.isActive && membership.currentPeriodEnd && (
				<p className={styles.text}>
					{periodEnd(
						membership.cancelAtPeriodEnd,
						day(membership.currentPeriodEnd),
						data?.cardLast4,
					)}
				</p>
			)}
			{membership?.interval && (
				<p className={styles.text}>
					{m.me_plan_is({
						plan: yearly ? m.plan_yearly() : m.plan_monthly(),
					})}
				</p>
			)}
			{data?.kit && (
				<p className={styles.text}>
					{data.kit.deliveredAt
						? m.me_kit_delivered({ date: day(data.kit.deliveredAt) })
						: m.me_kit_waiting()}
				</p>
			)}
			{data && data.invoices.length > 0 && (
				<ul className={styles.invoices}>
					{data.invoices.map((invoice) => (
						<li key={invoice.date}>
							<span>{month(invoice.date)}</span>
							<span className={styles.muted}>
								{formatMoney(invoice.amountCents, invoice.currency)}
								{invoice.receiptUrl && (
									<>
										{" · "}
										<a
											href={invoice.receiptUrl}
											target="_blank"
											rel="noreferrer"
											style={{ color: "var(--color-text)" }}
										>
											{m.me_receipt()}
										</a>
									</>
								)}
							</span>
						</li>
					))}
				</ul>
			)}
			{apple && <p className={styles.text}>{m.me_apple_billing()}</p>}
			<div className={styles.actions} hidden={apple}>
				<button
					type="button"
					className={styles.btn}
					disabled={!data || portal.isPending || leaving}
					aria-busy={portal.isPending || leaving || undefined}
					onClick={() => portal.mutate()}
				>
					<BusyLabel
						busy={portal.isPending || leaving}
						busyLabel={m.me_opening_portal()}
					>
						{membership && !membership.isActive
							? m.me_fix_payment()
							: m.me_manage_payment()}
					</BusyLabel>
				</button>
			</div>
			{portal.isError && (
				<span className={styles.muted}>{m.me_portal_failed()}</span>
			)}
		</section>
	);
}
