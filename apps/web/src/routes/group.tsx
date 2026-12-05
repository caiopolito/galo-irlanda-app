import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { PhoneReminder } from "#/features/account/PhoneReminder";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { useMe } from "#/features/admin/hooks/useMe";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { api, unwrap } from "#/lib/api";
import { withReturn } from "#/lib/return-path";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/group")({
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.group_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Group,
});

/** "Entrar no grupo" passa por aqui: o convite só aparece para quem tem conta (ADR 0027). */
function Group() {
	const me = useMe();

	if (me.isPending) return <PageLoader />;
	if (me.data === null)
		return <RedirectOnce to={() => withReturn("/sign-up", "/group")} />;
	if (me.isError)
		return <LoadError query={me}>{m.api_unreachable()}</LoadError>;

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<h1 className={styles.title}>{m.group_title()}</h1>
				<Invite />
				<PhoneReminder />
			</main>
		</>
	);
}

function Invite() {
	const group = useQuery({
		queryKey: ["account", "whatsapp"],
		queryFn: () => unwrap(api.GET("/api/account/whatsapp")),
	});

	if (group.isPending) return <PageLoader />;
	if (group.isError) return <LoadError query={group} />;
	if (!group.data.url) return <Notice>{m.group_missing()}</Notice>;

	return (
		<>
			<p className={styles.lead}>{m.group_lead()}</p>
			<a className={styles.join} href={group.data.url} rel="noreferrer">
				{m.group_open()}
			</a>
		</>
	);
}
