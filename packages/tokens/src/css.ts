import { type ColorToken, colors, fonts, layout, radius } from "./tokens.ts";

type Entry = readonly [name: string, value: string, note?: string];
type Section = readonly [title: string, entries: readonly Entry[]];

const kebab = (key: string) =>
	key.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);

const color = (key: ColorToken, note?: string): Entry => [
	`color-${kebab(key)}`,
	colors[key],
	note,
];

const px = (value: number) => `${value}px`;

const sections: readonly Section[] = [
	[
		"Fundo escuro",
		[
			color("bg"),
			color("bgDeep"),
			color("surface"),
			color("surfaceSunken"),
			color("line"),
			color("lineStrong"),
		],
	],
	[
		"Texto sobre fundo escuro",
		[color("text"), color("textSoft"), color("muted"), color("faint")],
	],
	[
		'Âmbar: destaque de ação e tempo (botões, horários, "Embarcando", anotações à mão)',
		[color("amber"), color("amberHover")],
	],
	[
		"Verde-trevo: Irlanda e pertencimento (trevo, DUB, confirmado, sócio). Nunca em botão nem horário.",
		[
			color(
				"green",
				"5.57:1 sobre --color-bg; sobre papel só gráfico ou texto >= 24px",
			),
			color("greenDeep", "texto sobre papel: 7.02:1"),
			color("greenWash", 'só fundo ("feltro de sinuca")'),
			[
				"tricolor",
				"linear-gradient(\n\t\t90deg,\n\t\tvar(--color-green) 0 33.33%,\n\t\tvar(--color-paper) 33.33% 66.66%,\n\t\tvar(--color-amber) 66.66%\n\t)",
			],
		],
	],
	[
		"Botão de entrada do Google (regras de marca dele): só nele",
		[color("white"), color("googleLine"), color("googleText")],
	],
	[
		'Fundo claro ("papel")',
		[
			color("paper"),
			color("paperLine"),
			color("ink"),
			color("inkSoft"),
			color("inkMuted"),
			color("inkFaint"),
		],
	],
	[
		"Retorno de ações: erro e sucesso (avisos, campos inválidos, exclusão)",
		[
			color("danger"),
			color("dangerText"),
			color("dangerLine"),
			color("dangerWash"),
			color("success"),
			color("successLine"),
			color("successWash"),
		],
	],
	[
		"Tipografia",
		[
			["font-display", `"${fonts.display}", Georgia, serif`],
			["font-body", `"${fonts.body}", system-ui, sans-serif`],
			["font-hand", `"${fonts.hand}", cursive`],
		],
	],
	[
		"",
		[
			["text-display", "clamp(48px, 7.4vw, 108px)"],
			["text-h2", "clamp(32px, 4vw, 52px)"],
			["text-h2-lg", "clamp(36px, 4.6vw, 64px)"],
			["text-lead", "clamp(16px, 1.4vw, 19px)"],
			["text-hand", "clamp(26px, 3vw, 40px)"],
			["tracking-tight", "-0.02em"],
		],
	],
	[
		"Raios",
		Object.entries(radius).map(
			([key, value]): Entry => [`radius-${key}`, px(value)],
		),
	],
	[
		"Sombras",
		[
			["shadow-float", "0 18px 40px rgb(0 0 0 / 0.45)"],
			["shadow-card", "0 24px 48px rgb(0 0 0 / 0.5)"],
		],
	],
	[
		"Superfícies com textura",
		[
			[
				"flap-gradient",
				"linear-gradient(#262421 0 49%, #0b0b0a 49% 51%, #1f1d1b 51%)",
			],
			[
				"stripes-dark",
				"repeating-linear-gradient(\n\t\t135deg,\n\t\t#24221f 0 14px,\n\t\t#1e1c1a 14px 28px\n\t)",
			],
			[
				"stripes-light",
				"repeating-linear-gradient(\n\t\t135deg,\n\t\t#e4dfd4 0 14px,\n\t\t#dcd6ca 14px 28px\n\t)",
			],
		],
	],
	[
		"Layout",
		[
			["container-max", px(layout.containerMax)],
			["gutter", "clamp(16px, 4vw, 56px)"],
			["section-y", "clamp(48px, 8vw, 112px)"],
			["tap-min", px(layout.tapMin)],
		],
	],
];

const HEADER = `/*
 * Gerado por packages/tokens (npm run tokens -w @galo/tokens): não editar à mão.
 * Tokens do layout "Painel de Embarque" — fonte: docs/DESIGN.md e docs/layout/Landing-A*.dc.html.
 * Componentes usam só estas variáveis; nada de hex solto nos módulos.
 */
`;

/** O `tokens.css` do site, com as variáveis em `:root`. */
export function renderCss() {
	const blocks = sections.map(([title, entries]) => {
		const lines = entries.map(([name, value, note]) => {
			const comment = note ? ` /* ${note} */` : "";
			return `\t--${name}: ${value};${comment}`;
		});
		return title ? [`\t/* ${title} */`, ...lines].join("\n") : lines.join("\n");
	});
	// Seção sem título: continuação da anterior (só uma linha em branco).
	const body = blocks.join("\n\n");
	return `${HEADER}:root {\n${body}\n}\n`;
}
