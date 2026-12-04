import { useLocation, useNavigate } from "@tanstack/react-router";
import type { MouseEvent, ReactNode } from "react";
import { localePath } from "#/lib/locale";

interface SectionLinkProps {
	/** A página onde as seções estão. */
	page: "/" | "/member";
	/** Id da seção; sem ele, o topo. */
	section?: string;
	/** Chamado quando o clique é atendido aqui (ex.: fechar o menu do celular). */
	onFollow?: () => void;
	active: boolean;
	className: string;
	activeClassName: string;
	children: ReactNode;
}

/** Link para uma seção de uma página. Quem decide se está marcado é a rolagem, não o endereço. */
export function SectionLink({
	page,
	section,
	onFollow,
	active,
	className,
	activeClassName,
	children,
}: SectionLinkProps) {
	const navigate = useNavigate();
	const onPage = useLocation({
		select: (location) =>
			(location.pathname.replace(/\/+$/, "") || "/") === page,
	});

	const go = async (event: MouseEvent) => {
		// Abrir em outra aba continua funcionando.
		if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey)
			return;
		event.preventDefault();
		onFollow?.();
		// Vindo de outra tela, o roteador rola depois de montar a página. Já nela, rolamos aqui:
		// assim clicar de novo na mesma seção também leva até ela.
		await navigate({
			to: page,
			hash: section,
			hashScrollIntoView: !onPage,
			resetScroll: !onPage,
		});
		if (!onPage) return;
		const target = section ? document.getElementById(section) : null;
		if (target) target.scrollIntoView();
		else window.scrollTo({ top: 0 });
	};

	return (
		<a
			href={localePath(section ? `${page}#${section}` : page)}
			className={active ? `${className} ${activeClassName}` : className}
			aria-current={active ? "location" : undefined}
			onClick={go}
		>
			{children}
		</a>
	);
}
