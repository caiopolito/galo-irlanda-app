/** Sócio: `member`, ou o nome antigo `socio` em contas anteriores, até a etapa de contrair (ADR 0030). */
export const isMember = (roles: readonly string[]) =>
	roles.includes("member") || roles.includes("socio");
