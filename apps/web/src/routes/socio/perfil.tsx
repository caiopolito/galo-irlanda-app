import { createFileRoute, redirect } from "@tanstack/react-router";

// O perfil agora é de qualquer conta e mora em /conta; links antigos continuam funcionando.
export const Route = createFileRoute("/socio/perfil")({
	beforeLoad: () => {
		throw redirect({ to: "/conta", replace: true });
	},
});
