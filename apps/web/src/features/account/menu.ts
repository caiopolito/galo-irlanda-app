import { isMember } from "#/lib/roles";
import { m } from "#/paraglide/messages.js";
export interface AccountLink {
	to: "/member" | "/account" | "/join" | "/admin";
	label: string;
}

/** O que o menu da conta oferece a cada um, conforme os papéis. */
export function accountLinks(roles: readonly string[]): AccountLink[] {
	const member = isMember(roles);
	const staff = roles.includes("admin") || roles.includes("editor");
	return [
		...(member ? ([{ to: "/member", label: m.member_area() }] as const) : []),
		{ to: "/account", label: m.my_profile() },
		...(member ? [] : ([{ to: "/join", label: m.become_member() }] as const)),
		...(staff ? ([{ to: "/admin", label: m.admin_panel() }] as const) : []),
	];
}

export function initial(displayName: string) {
	return displayName.trim().charAt(0).toUpperCase() || "?";
}
