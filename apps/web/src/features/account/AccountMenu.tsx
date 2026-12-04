import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Link, useLocation, useNavigate } from "@tanstack/react-router";
import { useEffect, useId, useRef, useState } from "react";
import { BusyLabel } from "#/components/feedback/BusyLabel";
import { LanguageLinks } from "#/components/layout/LanguageMenu";
import { useMe } from "#/features/admin/hooks/useMe";
import { api, unwrap } from "#/lib/api";
import { cx } from "#/lib/cx";
import { returnFrom } from "#/lib/return-path";
import { m } from "#/paraglide/messages.js";
import styles from "./AccountMenu.module.css";
import { accountLinks, initial } from "./menu";
import { forgetSession } from "./session";

interface AccountMenuProps {
	/** `up`: abre para cima e mostra o nome (rodapé da barra do admin). */
	placement?: "down" | "up";
}

/**
 * Quem está logado vê a inicial e o menu da conta; visitante vê "Entrar". A sessão só é conhecida no
 * navegador (o cookie é da API), então no SSR fica um espaço do mesmo tamanho.
 */
export function AccountMenu({ placement = "down" }: AccountMenuProps) {
	const me = useMe();
	const [open, setOpen] = useState(false);
	const root = useRef<HTMLDivElement>(null);
	const toggle = useRef<HTMLButtonElement>(null);
	const panelId = useId();
	const href = useLocation({ select: (location) => location.href });
	const pathname = useLocation({ select: (location) => location.pathname });
	const navigate = useNavigate();
	const queryClient = useQueryClient();

	const logout = useMutation({
		mutationFn: () => unwrap(api.POST("/api/auth/logout")),
		onSuccess: async () => {
			// Sai de tela privada antes de limpar, para ela não mandar para o /entrar.
			if (/^\/(member|admin|account)(\/|$)/.test(pathname))
				await navigate({ to: "/" });
			forgetSession(queryClient);
			setOpen(false);
		},
	});

	// Mudou de página (ou de seção): o menu fecha.
	// biome-ignore lint/correctness/useExhaustiveDependencies: o endereço é o gatilho
	useEffect(() => setOpen(false), [href]);

	useEffect(() => {
		if (!open) return;
		const outside = (event: PointerEvent) => {
			if (!root.current?.contains(event.target as Node)) setOpen(false);
		};
		const onKey = (event: KeyboardEvent) => {
			if (event.key !== "Escape") return;
			setOpen(false);
			toggle.current?.focus();
		};
		document.addEventListener("pointerdown", outside);
		document.addEventListener("keydown", onKey);
		return () => {
			document.removeEventListener("pointerdown", outside);
			document.removeEventListener("keydown", onKey);
		};
	}, [open]);

	if (me.isPending)
		return <span className={styles.placeholder} aria-hidden="true" />;

	const user = me.data;
	if (!user)
		return (
			<Link
				to="/sign-in"
				search={{ returnTo: returnFrom(pathname, href) }}
				className={styles.signIn}
			>
				<svg
					className={styles.signInIcon}
					width="20"
					height="20"
					viewBox="0 0 24 24"
					fill="none"
					stroke="currentColor"
					strokeWidth="1.8"
					aria-hidden="true"
				>
					<circle cx="12" cy="8" r="4" />
					<path d="M4 21c1.5-4 4.5-6 8-6s6.5 2 8 6" />
				</svg>
				<span className={styles.signInText}>{m.sign_in()}</span>
			</Link>
		);

	return (
		<div
			ref={root}
			className={cx(styles.root, placement === "up" && styles.up)}
		>
			<button
				ref={toggle}
				type="button"
				className={styles.toggle}
				aria-expanded={open}
				aria-controls={panelId}
				aria-label={m.account_menu({ name: user.displayName })}
				onClick={() => setOpen((value) => !value)}
			>
				<span className={styles.avatar} aria-hidden="true">
					{initial(user.displayName)}
				</span>
				{placement === "up" && (
					<span className={styles.name}>{user.displayName}</span>
				)}
				<span className={styles.caret} aria-hidden="true">
					▾
				</span>
			</button>
			<div id={panelId} className={styles.panel} hidden={!open}>
				<div className={styles.who}>
					<strong>{user.displayName}</strong>
					<span>{user.email}</span>
				</div>
				{accountLinks(user.roles).map((item) => (
					<Link
						key={item.to}
						to={item.to}
						className={styles.item}
						onClick={() => setOpen(false)}
					>
						{item.label}
					</Link>
				))}
				<div className={styles.languages}>
					<span className={styles.groupTitle}>{m.language()}</span>
					<ul>
						<LanguageLinks
							itemClassName={cx(styles.item, styles.language)}
							onPick={() => setOpen(false)}
						/>
					</ul>
				</div>
				<button
					type="button"
					className={cx(styles.item, styles.leave)}
					disabled={logout.isPending}
					aria-busy={logout.isPending || undefined}
					onClick={() => logout.mutate()}
				>
					<BusyLabel busy={logout.isPending} busyLabel={m.signing_out()}>
						{m.sign_out()}
					</BusyLabel>
				</button>
			</div>
		</div>
	);
}
