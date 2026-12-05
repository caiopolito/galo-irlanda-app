import { useAccount } from "@galo/shared";
import { Link } from "@tanstack/react-router";
import { Notice } from "#/features/admin/ui/Notice";
import { m } from "#/paraglide/messages.js";

/**
 * Conta criada pelo Google ou Apple nasce sem telefone (ADR 0039): o site pede, sem travar nada.
 * `link`: fora do perfil, leva até lá.
 */
export function PhoneReminder({ link = true }: { link?: boolean }) {
	const account = useAccount();
	if (!account.data || account.data.phone) return null;

	return (
		<Notice>
			{m.phone_missing()}{" "}
			{link && <Link to="/account">{m.phone_missing_action()}</Link>}
		</Notice>
	);
}
