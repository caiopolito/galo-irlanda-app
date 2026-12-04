import { createFileRoute, Link } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { DeleteAccount } from "#/features/account/DeleteAccount";
import { ProfileForm } from "#/features/account/ProfileForm";
import { Sessions } from "#/features/account/Sessions";
import { SignInRedirect } from "#/features/account/SignInRedirect";
import { useAccount } from "#/features/account/useAccount";
import { useMe } from "#/features/admin/hooks/useMe";
import admin from "#/features/admin/ui/admin.module.css";
import styles from "#/features/member/member.module.css";

export const Route = createFileRoute("/conta")({
	// Só no navegador: depende do cookie de sessão.
	ssr: false,
	head: () => ({
		meta: [
			{ title: "Sua conta · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: AccountPage,
});

function AccountPage() {
	const me = useMe();

	if (me.isPending) return <PageLoader />;
	if (me.data === null) return <SignInRedirect />;
	if (me.isError)
		return <LoadError query={me}>Não foi possível falar com a API.</LoadError>;

	return (
		<>
			<SimpleHeader />
			<Account />
		</>
	);
}

function Account() {
	const account = useAccount();

	return (
		<main className={styles.main} style={{ maxWidth: 640 }}>
			<h1 className={styles.h2Big}>Sua conta</h1>
			{account.isPending && <PageLoader />}
			{account.isError && <LoadError query={account} />}
			{account.data && (
				<>
					<section className={admin.card}>
						<h2 className={admin.cardTitle}>Sócio</h2>
						{account.data.memberNumber === null ? (
							<p className={admin.muted} style={{ margin: 0 }}>
								Sua conta ainda não é de sócio.{" "}
								<Link to="/seja-socio">Seja sócio</Link>
							</p>
						) : (
							<p className={admin.muted} style={{ margin: 0 }}>
								Sócio nº {String(account.data.memberNumber).padStart(4, "0")}.{" "}
								<Link to="/socio">Ir para a área do sócio</Link>
							</p>
						)}
					</section>
					<ProfileForm key={account.data.version} account={account.data} />
					<Sessions />
					<DeleteAccount email={account.data.email} />
				</>
			)}
		</main>
	);
}
