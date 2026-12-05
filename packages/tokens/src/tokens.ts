/*
 * Tokens do layout "Painel de Embarque" — fonte: docs/DESIGN.md e docs/layout/Landing-A*.dc.html.
 * Fonte única para o site (gera `tokens.css`) e para o app (importa estes objetos). ADR 0034.
 */

export const colors = {
	// Fundo escuro
	bg: "#121110",
	bgDeep: "#0b0b0a",
	surface: "#1c1b19",
	surfaceSunken: "#161514",
	line: "#2a2826",
	lineStrong: "#3d3a35",

	// Texto sobre fundo escuro
	text: "#f4f1ea",
	textSoft: "#d3cec4",
	muted: "#a8a398",
	faint: "#8c887f",

	// Âmbar: ação e tempo
	amber: "#f5a524",
	amberHover: "#ffc35c",

	// Verde-trevo: Irlanda e pertencimento. Nunca em botão nem horário.
	green: "#3a9d68",
	greenDeep: "#1e5c3c",
	greenWash: "#17241c",

	// Fundo claro ("papel")
	paper: "#f4f1ea",
	paperLine: "#c9c3b6",
	ink: "#121110",
	inkSoft: "#3d3a34",
	inkMuted: "#6b665c",
	inkFaint: "#5c574e",

	// Botão "Continuar com o Google" (regras de marca do Google, tema claro): só nele
	white: "#ffffff",
	googleLine: "#747775",
	googleText: "#1f1f1f",

	// Retorno de ações
	danger: "#ff8a7a",
	dangerText: "#ffb4a8",
	dangerLine: "#6b2b24",
	dangerWash: "#2a1512",
	success: "#cfe3a2",
	successLine: "#3d4a24",
	successWash: "#1a2112",
} as const;

export type ColorToken = keyof typeof colors;

/** Famílias das fontes (o site acrescenta as alternativas; o app registra com esses nomes). */
export const fonts = {
	display: "Young Serif",
	body: "Figtree Variable",
	hand: "Reenie Beanie",
} as const;

/** Raios, em px. */
export const radius = {
	sm: 8,
	md: 16,
	lg: 20,
	xl: 24,
	"2xl": 28,
	pill: 999,
} as const;

/** Medidas de layout, em px. */
export const layout = {
	containerMax: 1240,
	/** Alvo de toque mínimo (acessibilidade). */
	tapMin: 44,
} as const;
