/**
 * Os endereços em português, de antes do ADR 0030. Continuam valendo para sempre: estão em QR de
 * carteirinha, passe do Google Wallet, e-mails, links de indicação e favoritos.
 */
const PATHS: Record<string, string> = {
	"/entrar": "/sign-in",
	"/criar-conta": "/sign-up",
	"/criar-conta/confirmar": "/sign-up/confirm",
	"/conta": "/account",
	"/socio": "/member",
	"/socio/perfil": "/account",
	"/seja-socio": "/join",
	"/seja-socio/dados": "/join/details",
	"/seja-socio/obrigado": "/join/thanks",
	"/grupo": "/group",
	"/privacidade": "/privacy",
	"/descadastrar": "/unsubscribe",
	"/admin/eventos": "/admin/events",
	"/admin/eventos/novo": "/admin/events/new",
	"/admin/noticias": "/admin/posts",
	"/admin/noticias/novo": "/admin/posts/new",
	"/admin/fotos": "/admin/photos",
	"/admin/cidades": "/admin/cities",
	"/admin/locais": "/admin/venues",
	"/admin/marcos": "/admin/milestones",
	"/admin/socios": "/admin/members",
	"/admin/votacoes": "/admin/polls",
	"/admin/beneficios": "/admin/benefits",
	"/admin/documentos": "/admin/documents",
	"/admin/configuracoes": "/admin/settings",
	"/admin/usuarios": "/admin/users",
	"/admin/historico": "/admin/history",
};

/** Endereços com um identificador no fim. */
const PREFIXES: [string, string][] = [
	["/carteirinha/", "/card/"],
	["/admin/eventos/", "/admin/events/"],
	["/admin/noticias/", "/admin/posts/"],
];

const PARAMS: Record<string, string> = {
	tarifa: "plan",
	voltar: "returnTo",
	cancelado: "canceled",
};

/** As âncoras de cada página, já pelo endereço novo. */
const ANCHORS: Record<string, Record<string, string>> = {
	"/": {
		"#partidas": "#matches",
		"#cidades": "#pubs",
		"#torcida": "#news",
		"#fotos": "#photos",
		"#escalas": "#timeline",
		"#socio": "#join",
	},
	"/member": {
		"#carteirinha": "#card",
		"#jogos": "#matches",
		"#pagamentos": "#billing",
		"#votacao": "#polls",
		"#beneficios": "#benefits",
	},
};

function newPath(path: string) {
	if (PATHS[path]) return PATHS[path];
	for (const [from, to] of PREFIXES)
		if (path.startsWith(from)) return to + path.slice(from.length);
	return null;
}

/**
 * O endereço atual de um link antigo (caminho, consulta e âncora), ou `null` se não houver o que
 * mudar. Só devolve caminhos do próprio site.
 */
export function modernHref(href: string): string | null {
	const url = new URL(href, "http://site");
	const bare = url.pathname.replace(/(?<=.)\/+$/, "");
	const renamed = newPath(bare);
	const path = renamed ?? url.pathname;
	let changed = renamed !== null;

	const query = new URLSearchParams();
	for (const [key, value] of url.searchParams) {
		const name = PARAMS[key];
		if (name) changed = true;
		// O destino de volta também pode ser um endereço antigo.
		query.append(
			name ?? key,
			name === "returnTo" ? (modernHref(value) ?? value) : value,
		);
	}

	const anchor = ANCHORS[path]?.[url.hash];
	if (anchor) changed = true;

	// "//outro.site" não é um caminho: o navegador sairia do site.
	if (!changed || path.startsWith("//")) return null;
	const search = query.size > 0 ? `?${query}` : "";
	return `${path}${search}${anchor ?? url.hash}`;
}
