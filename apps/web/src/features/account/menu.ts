export interface AccountLink {
	to: "/socio" | "/socio/perfil" | "/seja-socio" | "/admin";
	label: string;
}

/** O que o menu da conta oferece a cada um, conforme os papéis. */
export function accountLinks(roles: readonly string[]): AccountLink[] {
	const member = roles.includes("socio");
	const staff = roles.includes("admin") || roles.includes("editor");
	return [
		...(member
			? ([
					{ to: "/socio", label: "Área do sócio" },
					{ to: "/socio/perfil", label: "Meu perfil" },
				] as const)
			: ([{ to: "/seja-socio", label: "Seja sócio" }] as const)),
		...(staff ? ([{ to: "/admin", label: "Painel admin" }] as const) : []),
	];
}

export function initial(displayName: string) {
	return displayName.trim().charAt(0).toUpperCase() || "?";
}
