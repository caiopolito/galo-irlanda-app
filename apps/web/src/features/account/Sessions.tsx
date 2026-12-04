import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { api, unwrap } from "#/lib/api";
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
			<h2 className={admin.cardTitle}>Sessão</h2>
			<div className={admin.actions}>
				<AdminButton
					busy={leave.isPending && leave.variables === false}
					disabled={leave.isPending}
					busyLabel="Saindo…"
					onClick={() => leave.mutate(false)}
				>
					Sair
				</AdminButton>
				<AdminButton
					variant="ghost"
					busy={leave.isPending && leave.variables === true}
					disabled={leave.isPending}
					busyLabel="Saindo…"
					onClick={() => leave.mutate(true)}
				>
					Sair de todos os aparelhos
				</AdminButton>
			</div>
		</section>
	);
}
