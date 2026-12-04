export interface AccountLink {
	to: "/member" | "/account" | "/join" | "/admin";
	label: string;
}

/** O que o menu da conta oferece a cada um, conforme os papéis. */
export function accountLinks(roles: readonly string[]): AccountLink[] {
	const member = roles.includes("socio");
	const staff = roles.includes("admin") || roles.includes("editor");
	return [
		...(member ? ([{ to: "/member", label: "Área do sócio" }] as const) : []),
		{ to: "/account", label: "Meu perfil" },
		...(member ? [] : ([{ to: "/join", label: "Seja sócio" }] as const)),
		...(staff ? ([{ to: "/admin", label: "Painel admin" }] as const) : []),
	];
}

export function initial(displayName: string) {
	return displayName.trim().charAt(0).toUpperCase() || "?";
}
