import {
	createFileRoute,
	Link,
	Outlet,
	useLocation,
} from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { Brand } from "#/components/layout/Brand";
import { SectionLink } from "#/components/layout/SectionLink";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { AccountMenu } from "#/features/account/AccountMenu";
import { PhoneReminder } from "#/features/account/PhoneReminder";
import { SignInRedirect } from "#/features/account/SignInRedirect";
import { useMe } from "#/features/admin/hooks/useMe";
import { Notice } from "#/features/admin/ui/Notice";
import styles from "#/features/member/member.module.css";
import { useActiveSection } from "#/lib/scroll/use-active-section";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/member")({
	// Área do sócio roda só no navegador: depende do cookie de sessão.
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.me_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: MemberShell,
});

const TOP_NAV = [
	{ id: "home", hash: undefined, label: m.me_nav_home },
	{ id: "matches", hash: "matches", label: m.me_nav_matches },
	{ id: "billing", hash: "billing", label: m.me_nav_payments },
	{ id: "polls", hash: "polls", label: m.me_nav_polls },
	{ id: "benefits", hash: "benefits", label: m.me_nav_benefits },
] as const;

const BOTTOM_NAV = [
	{
		to: "/member",
		hash: undefined,
		id: "card",
		label: m.me_tab_card,
		icon: "M5 6h14a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2zM14 6v13",
	},
	{
		to: "/member",
		hash: "matches",
		id: "matches",
		label: m.me_tab_matches,
		icon: "M6 5h12a3 3 0 0 1 3 3v10a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V8a3 3 0 0 1 3-3zM3 10h18M8 3v4M16 3v4",
	},
	{
		to: "/member",
		hash: "polls",
		id: "polls",
		label: m.me_nav_polls,
		icon: "M5 20V10M12 20V4M19 20v-7",
	},
	{
		to: "/account",
		hash: undefined,
		id: "profile",
		label: m.me_tab_profile,
		icon: "M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM4 21c1.5-4 4.5-6 8-6s6.5 2 8 6",
	},
] as const;

/** Os menus seguem a ordem da página: assim a marcação anda sempre para a frente. */
const TOP_SECTIONS = TOP_NAV.flatMap((item) => item.hash ?? []);
const BOTTOM_SECTIONS = BOTTOM_NAV.flatMap((item) => item.hash ?? []);

function Icon({ d }: { d: string }) {
	return (
		<svg
			width="22"
			height="22"
			viewBox="0 0 24 24"
			fill="none"
			stroke="currentColor"
			strokeWidth="1.8"
			aria-hidden="true"
		>
			<path d={d} />
		</svg>
	);
}

function MemberShell() {
	const me = useMe();
	const location = useLocation();
	const onDashboard = /^\/member\/?$/.test(location.pathname);
	const ready = onDashboard && Boolean(me.data);
	const hash = location.hash || undefined;
	const topSection = useActiveSection(TOP_SECTIONS, hash, ready);
	const bottomSection = useActiveSection(BOTTOM_SECTIONS, hash, ready);

	if (me.isPending) return <PageLoader />;
	if (me.data === null) return <SignInRedirect />;
	if (me.isError)
		return <LoadError query={me}>{m.api_unreachable()}</LoadError>;

	if (!me.data.roles.includes("member")) {
		const staff =
			me.data.roles.includes("admin") || me.data.roles.includes("editor");
		return (
			<>
				<SimpleHeader />
				<main className={styles.main}>
					<Notice>
						{m.me_not_member()} <Link to="/join">{m.become_member()}</Link>
						{staff && (
							<>
								{" "}
								{m.me_or_back()} <Link to="/admin">{m.me_admin()}</Link>
							</>
						)}
						.
					</Notice>
				</main>
			</>
		);
	}

	return (
		<div className={styles.shell}>
			<header className={styles.header}>
				<div className={styles.headerInner}>
					<Brand />
					<nav aria-label={m.member_area()} className={styles.topNav}>
						{TOP_NAV.map((item) => (
							<SectionLink
								page="/member"
								key={item.id}
								section={item.hash}
								active={topSection === (item.hash ?? null)}
								className={styles.topNavLink}
								activeClassName={styles.topNavLinkActive}
							>
								{item.label()}
							</SectionLink>
						))}
					</nav>
					<AccountMenu />
				</div>
			</header>
			<div className={styles.reminder}>
				<PhoneReminder />
			</div>
			<Outlet />
			<nav aria-label={m.member_area()} className={styles.bottomNav}>
				{BOTTOM_NAV.map((item) =>
					item.to === "/member" ? (
						<SectionLink
							page="/member"
							key={item.id}
							section={item.hash}
							active={bottomSection === (item.hash ?? null)}
							className={styles.bottomNavLink}
							activeClassName={styles.bottomNavLinkActive}
						>
							<Icon d={item.icon} />
							{item.label()}
						</SectionLink>
					) : (
						<Link
							key={item.id}
							to={item.to}
							activeProps={{ className: styles.bottomNavLinkActive }}
							className={styles.bottomNavLink}
						>
							<Icon d={item.icon} />
							{item.label()}
						</Link>
					),
				)}
			</nav>
		</div>
	);
}
