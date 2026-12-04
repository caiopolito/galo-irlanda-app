/**
 * Idioma usado pelo `Intl` (datas, dinheiro, nomes de países). Cada app diz de onde ele vem: o site
 * lê do endereço (Paraglide, ADR 0031); o app, da conta ou do aparelho. Sem configuração, português.
 */
let resolve: () => string = () => "pt-BR";

export function setIntlLocale(resolver: () => string) {
	resolve = resolver;
}

/** Para `Intl`: "pt-BR" ou "en-IE" (inglês como se escreve na Irlanda). */
export const intlLocale = () => resolve();
