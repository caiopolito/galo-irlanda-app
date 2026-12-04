import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { api, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";
import { forgetSession } from "./session";

export function Sessions() {
	const navigate = useNavigate();
	const queryClient = useQueryClient();
	const leave = useMutation({
		mutationFn: (everywhere: boolean) =>
			unwrap(
				everywhere
					? api.POST("/api/auth/logout-everywhere")
					: api.POST("/api/auth/logout"),
			),
		onSuccess: async () => {
			await navigate({ to: "/" });
			forgetSession(queryClient);
		},
	});

	return (
		<section className={admin.card}>
			<h2 className={admin.cardTitle}>{m.acc_session()}</h2>
			<div className={admin.actions}>
				<AdminButton
					busy={leave.isPending && leave.variables === false}
					disabled={leave.isPending}
					busyLabel={m.signing_out()}
					onClick={() => leave.mutate(false)}
				>
					{m.sign_out()}
				</AdminButton>
				<AdminButton
					variant="ghost"
					busy={leave.isPending && leave.variables === true}
					disabled={leave.isPending}
					busyLabel={m.signing_out()}
					onClick={() => leave.mutate(true)}
				>
					{m.acc_sign_out_all()}
				</AdminButton>
			</div>
		</section>
	);
}
