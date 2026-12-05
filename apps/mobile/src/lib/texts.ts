import { setApiErrorTexts, setIntlLocale } from "@galo/shared";

// Provisório: os catálogos do site vão para os pacotes junto com as telas de sócio (plano, D10).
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
			offline: "No answer from the server",
			retry: "Try again",
			legal:
				"Independent group of Atlético supporters in Ireland. Not officially linked to Clube Atlético Mineiro.",
			signIn: "Sign in",
			signOut: "Sign out",
			hello: (name: string) => `Hello, ${name}.`,
			member: "Member of the Massa",
			notMember: "Your account is not a member account yet.",
			emailLead: "We e-mail you a code. No password.",
			email: "E-mail",
			sendCode: "Send me the code",
			codeLead: (email: string) =>
				`If ${email} is registered, we've sent a 6-digit code. It lasts 15 minutes.`,
			code: "Code",
			confirm: "Sign in",
			again: "Use another e-mail or ask again",
			back: "Back",
		}
	: {
			tagline: "O Galo nunca joga sozinho.",
			dublin: "Dublin",
			bh: "Brasília",
			checking: "Chamando o servidor…",
			offline: "O servidor não respondeu",
			retry: "Tentar de novo",
			legal:
				"Torcida independente de atleticanos na Irlanda. Sem vínculo oficial com o Clube Atlético Mineiro.",
			signIn: "Entrar",
			signOut: "Sair",
			hello: (name: string) => `Olá, ${name}.`,
			member: "Sócio da Massa",
			notMember: "Sua conta ainda não é de sócio.",
			emailLead: "Mandamos um código para o seu e-mail. Sem senha.",
			email: "E-mail",
			sendCode: "Me manda o código",
			codeLead: (email: string) =>
				`Se ${email} estiver cadastrado, mandamos um código de 6 dígitos. Ele vale por 15 minutos.`,
			code: "Código",
			confirm: "Entrar",
			again: "Usar outro e-mail ou pedir de novo",
			back: "Voltar",
		};

setApiErrorTexts(
	english
		? {
				conflict: () => "Something changed meanwhile. Try again.",
				forbidden: () => "You can't do this.",
				fields: () => "Check the fields.",
				generic: () => "Something went wrong.",
				network: () => "No connection. Try again.",
			}
		: {
				conflict: () => "Algo mudou nesse meio-tempo. Tente de novo.",
				forbidden: () => "Você não pode fazer isso.",
				fields: () => "Confira os campos.",
				generic: () => "Deu algo errado.",
				network: () => "Sem conexão. Tente de novo.",
			},
);
