import { useMutation } from "@tanstack/react-query";
import { createFileRoute, Link, Outlet } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { SimpleHeader } from "#/components/layout/SimpleHeader";
import { Logo } from "#/components/ui/Logo";
import { AccountMenu } from "#/features/account/AccountMenu";
import { SignInRedirect } from "#/features/account/SignInRedirect";
import { useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import shell from "#/features/admin/ui/AdminShell.module.css";
import { Notice } from "#/features/admin/ui/Notice";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin")({
	// O admin roda só no navegador: depende do cookie de sessão e não precisa de SEO.
	ssr: false,
	head: () => ({
		meta: [
			{ title: "Admin · Galo Irlanda" },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: AdminLayout,
});

const NAV = [
	{
		to: "/admin/events",
		get label() {
			return m.adm_nav_events();
		},
	},
	{
		to: "/admin/posts",
		get label() {
			return m.adm_nav_posts();
		},
	},
	{
		to: "/admin/photos",
		get label() {
			return m.adm_photos();
		},
	},
	{
		to: "/admin/cities",
		get label() {
			return m.adm_cities();
		},
	},
	{
		to: "/admin/venues",
		get label() {
			return m.adm_venues();
		},
	},
	{
		to: "/admin/milestones",
		get label() {
			return m.adm_milestones();
		},
	},
	{
		to: "/admin/members",
		get label() {
			return m.adm_members();
		},
	},
	{
		to: "/admin/kits",
		get label() {
			return m.adm_kits();
		},
	},
	{
		to: "/admin/products",
		get label() {
			return m.adm_shop();
		},
	},
	{
		to: "/admin/orders",
		get label() {
			return m.adm_orders();
		},
	},
	{
		to: "/admin/polls",
		get label() {
			return m.adm_polls();
		},
	},
	{
		to: "/admin/benefits",
		get label() {
			return m.adm_benefits();
		},
	},
	{
		to: "/admin/documents",
		get label() {
			return m.adm_documents();
		},
	},
	{
		to: "/admin/settings",
		get label() {
			return m.adm_settings();
		},
	},
] as const;

const ADMIN_NAV = [
	{
		to: "/admin/users",
		get label() {
			return m.adm_users();
		},
	},
	{
		to: "/admin/history",
		get label() {
			return m.adm_history();
		},
	},
] as const;

function AdminLayout() {
	const me = useMe();

	const rebuild = useMutation({
		mutationFn: () => unwrap(api.POST("/api/admin/publishing/rebuild")),
		meta: { success: m.adm_rebuild_done() },
	});

	if (me.isPending) return <PageLoader />;
	if (me.data === null) return <SignInRedirect />;
	if (me.isError) return <LoadError query={me}>{m.adm_api_down()}</LoadError>;

	const user = me.data;
	const isAdmin = user.roles.includes("admin");
	const canEdit = isAdmin || user.roles.includes("editor");
	if (!canEdit)
		return (
			<>
				<SimpleHeader />
				<main className={shell.main}>
					<Notice tone="error">{m.adm_no_access()}</Notice>
				</main>
			</>
		);

	return (
		<div className={shell.shell}>
			<aside className={shell.sidebar}>
				<Link to="/" className={shell.brand}>
					<Logo size={32} decorative />
					Galo Irlanda
				</Link>
				<nav className={shell.nav} aria-label={m.adm_role_admin()}>
					{[...NAV, ...(isAdmin ? ADMIN_NAV : [])].map((item) => (
						<Link
							key={item.to}
							to={item.to}
							className={shell.navLink}
							activeProps={{
								className: `${shell.navLink} ${shell.navLinkActive}`,
							}}
						>
							{item.label}
						</Link>
					))}
				</nav>
				<AdminButton
					variant="primary"
					busy={rebuild.isPending}
					busyLabel={m.adm_publishing()}
					onClick={() => rebuild.mutate()}
				>
					{m.adm_publish_now_site()}
				</AdminButton>
				<AccountMenu placement="up" />
			</aside>
			<main className={shell.main}>
				<Outlet />
			</main>
		</div>
	);
}
