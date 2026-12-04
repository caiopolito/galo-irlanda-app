import { useQuery } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { RedirectOnce } from "#/features/account/RedirectOnce";
import { useMe } from "#/features/admin/hooks/useMe";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/signup.module.css";
import { api, unwrap } from "#/lib/api";
import { withReturn } from "#/lib/return-path";

export const Route = createFileRoute("/grupo")({
	ssr: false,
	head: () => ({
		meta: [
			{ title: "Grupo da torcida · Galo Irlanda" },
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
		return <RedirectOnce to={() => withReturn("/criar-conta", "/grupo")} />;
	if (me.isError)
		return <LoadError query={me}>Não foi possível falar com a API.</LoadError>;

	return (
		<>
			<SimpleHeader />
			<main className={styles.result}>
				<h1 className={styles.title}>O grupo da torcida</h1>
				<Invite />
			</main>
		</>
	);
}

function Invite() {
	const group = useQuery({
		queryKey: ["account", "whatsapp"],
		queryFn: () => unwrap(api.GET("/api/conta/whatsapp")),
	});

	if (group.isPending) return <PageLoader />;
	if (group.isError) return <LoadError query={group} />;
	if (!group.data.url)
		return <Notice>O link do grupo ainda não foi cadastrado.</Notice>;

	return (
		<>
			<p className={styles.lead}>
				É no WhatsApp que a Massa combina o pub, a pelada e a carona. O convite
				é só para quem tem conta: não repasse.
			</p>
			<a className={styles.join} href={group.data.url} rel="noreferrer">
				Abrir o grupo no WhatsApp →
			</a>
		</>
	);
}
