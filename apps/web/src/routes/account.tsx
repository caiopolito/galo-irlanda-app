import { useAccount } from "@galo/shared";
import { createFileRoute, Link } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { DeleteAccount } from "#/features/account/DeleteAccount";
import { MyData } from "#/features/account/MyData";
import { PhoneReminder } from "#/features/account/PhoneReminder";
import { ProfileForm } from "#/features/account/ProfileForm";
import { Sessions } from "#/features/account/Sessions";
import { SignInRedirect } from "#/features/account/SignInRedirect";
import { useMe } from "#/features/admin/hooks/useMe";
import admin from "#/features/admin/ui/admin.module.css";
import styles from "#/features/member/member.module.css";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/account")({
	// Só no navegador: depende do cookie de sessão.
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.acc_page_title() },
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
		return <LoadError query={me}>{m.api_unreachable()}</LoadError>;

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
			<h1 className={styles.h2Big}>{m.acc_title()}</h1>
			{account.isPending && <PageLoader />}
			{account.isError && <LoadError query={account} />}
			{account.data && (
				<>
					<section className={admin.card}>
						<h2 className={admin.cardTitle}>{m.acc_member()}</h2>
						{account.data.memberNumber === null ? (
							<p className={admin.muted} style={{ margin: 0 }}>
								{m.me_not_member()} <Link to="/join">{m.become_member()}</Link>
							</p>
						) : (
							<p className={admin.muted} style={{ margin: 0 }}>
								{m.acc_member_number({
									number: String(account.data.memberNumber).padStart(4, "0"),
								})}{" "}
								<Link to="/member">{m.acc_to_member_area()}</Link>
							</p>
						)}
					</section>
					<PhoneReminder link={false} />
					<ProfileForm key={account.data.version} account={account.data} />
					<Sessions />
					<MyData />
					<DeleteAccount email={account.data.email} />
				</>
			)}
		</main>
	);
}
