/**
 * Link universal que abre o app (AASA em apps/web/public/.well-known): o site usa `/en/sign-in` no inglês,
 * mas o app tem uma tela só. O token vai junto para `/sign-in`, que conclui o login.
 */
export function redirectSystemPath({
	path,
	initial,
}: {
	path: string;
	initial: boolean;
}) {
	// Volta do pagamento: quem trata é a tela que abriu o navegador. Vazio não navega.
	if (path.includes("checkout-return")) return initial ? "/" : "";
	return path.replace(/^(https?:\/\/[^/]+)?\/en\/sign-in/, "$1/sign-in");
}
