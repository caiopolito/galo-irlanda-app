import { setIntlLocale } from "@galo/shared";

// Provisório, só para o esqueleto: os catálogos do site vão para os pacotes com a fase de login (plano, D10).
const english = !Intl.DateTimeFormat()
	.resolvedOptions()
	.locale.toLowerCase()
	.startsWith("pt");

setIntlLocale(() => (english ? "en-IE" : "pt-BR"));

export const texts = english
	? {
			tagline: "Galo never plays alone.",
			dublin: "Dublin",
			bh: "Brasília",
			checking: "Reaching the server…",
			online: "Server online",
			offline: "No answer from the server",
			retry: "Try again",
			legal:
				"Independent group of Atlético supporters in Ireland. Not officially linked to Clube Atlético Mineiro.",
		}
	: {
			tagline: "O Galo nunca joga sozinho.",
			dublin: "Dublin",
			bh: "Brasília",
			checking: "Chamando o servidor…",
			online: "Servidor no ar",
			offline: "O servidor não respondeu",
			retry: "Tentar de novo",
			legal:
				"Torcida independente de atleticanos na Irlanda. Sem vínculo oficial com o Clube Atlético Mineiro.",
		};
