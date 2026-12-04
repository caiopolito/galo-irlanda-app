import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { type FormEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import admin from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { ApiError, api, unwrap } from "#/lib/api";
import { forgetSession } from "./session";

/** Excluir a conta (ADR 0028): primeiro os avisos, depois o e-mail digitado como confirmação. */
export function DeleteAccount({ email }: { email: string }) {
	const [open, setOpen] = useState(false);

	return (
		<section className={admin.card}>
			<h2 className={admin.cardTitle}>Excluir conta</h2>
			<p className={admin.muted} style={{ margin: 0 }}>
				Apaga seus dados do site. Não dá pra desfazer.
			</p>
			{open ? (
				<Confirmation email={email} onCancel={() => setOpen(false)} />
			) : (
				<div className={admin.actions}>
					<AdminButton variant="danger" onClick={() => setOpen(true)}>
						Excluir minha conta
					</AdminButton>
				</div>
			)}
		</section>
	);
}

function Confirmation({
	email,
	onCancel,
}: {
	email: string;
	onCancel: () => void;
}) {
	const navigate = useNavigate();
	const queryClient = useQueryClient();
	const [confirmEmail, setConfirmEmail] = useState("");
	const [keepForNewsletter, setKeep] = useState(false);
	const check = useQuery({
		queryKey: ["account", "deletion"],
		queryFn: () => unwrap(api.GET("/api/account/deletion")),
		staleTime: 0,
	});
	const remove = useMutation({
		mutationFn: () =>
			unwrap(
				api.POST("/api/account/delete", {
					body: { confirmEmail, keepForNewsletter },
				}),
			),
		onSuccess: async () => {
			await navigate({ to: "/" });
			forgetSession(queryClient);
		},
		meta: { success: "Conta excluída. Até uma próxima!", inlineError: true },
	});
	const error = remove.error instanceof ApiError ? remove.error : null;

	if (check.isPending) return <Skeleton />;
	if (check.isError) return <LoadError query={check} />;

	if (check.data.blocker)
		return (
			<>
				<Notice>
					{check.data.blocker}{" "}
					<Link to="/member" hash="billing">
						Ir para a mensalidade
					</Link>
				</Notice>
				<div className={admin.actions}>
					<AdminButton onClick={onCancel}>Voltar</AdminButton>
				</div>
			</>
		);

	const submit = (event: FormEvent) => {
		event.preventDefault();
		remove.mutate();
	};

	return (
		<form onSubmit={submit} style={{ display: "contents" }}>
			{check.data.losesPaidTime && (
				<Notice>
					Você ainda tem tempo pago na assinatura. Excluindo agora, ele se
					perde.
				</Notice>
			)}
			{check.data.pendingKit && (
				<Notice>
					Seu kit ainda não foi entregue. Excluindo agora, ele sai da lista de
					entregas: combine com a diretoria antes.
				</Notice>
			)}
			<label className={admin.checkbox}>
				<input
					type="checkbox"
					checked={keepForNewsletter}
					onChange={(e) => setKeep(e.target.checked)}
				/>
				Manter meu nome e e-mail para receber novidades
			</label>
			<Field
				label={`Para confirmar, digite ${email}`}
				error={error?.field("confirmEmail")}
			>
				{(id, invalid) => (
					<input
						id={id}
						type="email"
						required
						autoComplete="off"
						className={inputClass(invalid)}
						value={confirmEmail}
						onChange={(e) => setConfirmEmail(e.target.value)}
					/>
				)}
			</Field>
			{error && !error.field("confirmEmail") && (
				<Notice tone="error">{error.field("account") ?? error.summary}</Notice>
			)}
			<div className={admin.actions}>
				<AdminButton
					type="submit"
					variant="danger"
					busy={remove.isPending}
					busyLabel="Excluindo…"
				>
					Excluir de vez
				</AdminButton>
				<AdminButton variant="ghost" onClick={onCancel}>
					Desistir
				</AdminButton>
			</div>
		</form>
	);
}
