/**
 * Opções do Paraglide (ADR 0031), usadas pelo Vite e pelo `scripts/compile-messages.mjs`.
 * Português sem prefixo, inglês em `/en`; o endereço decide o idioma.
 * @type {import("@inlang/paraglide-js").CompilerOptions}
 */
export const paraglideOptions = {
	project: "./project.inlang",
	outdir: "./src/paraglide",
	emitTsDeclarations: true,
	strategy: ["url", "baseLocale"],
	urlPatterns: [
		{
			pattern: "/",
			localized: [
				["en", "/en"],
				["pt-BR", "/"],
			],
		},
		{
			pattern: "/:path(.*)?",
			localized: [
				["en", "/en/:path(.*)?"],
				["pt-BR", "/:path(.*)?"],
			],
		},
	],
};
