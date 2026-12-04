import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { type FormEvent, useRef, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { SkeletonRows } from "#/components/feedback/Skeleton";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import styles from "#/features/admin/ui/admin.module.css";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { ApiError, api, apiBaseUrl, unwrap } from "#/lib/api";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/documents")({
	component: Documents,
});

function Documents() {
	const documents = useQuery({
		queryKey: ["documents"],
		queryFn: () => unwrap(api.GET("/api/admin/documents")),
	});
	return (
		<div className={styles.page}>
			<PageHeader title={m.adm_documents()} subtitle={m.adm_documents_sub()} />
			<UploadForm />
			{documents.isError && <LoadError query={documents} />}
			<div className={styles.tableWrap}>
				<table className={styles.table}>
					<thead>
						<tr>
							<th scope="col">{m.adm_document()}</th>
							<th scope="col">{m.adm_order()}</th>
							<th scope="col">{m.adm_published_m()}</th>
							<th scope="col" />
						</tr>
					</thead>
					<tbody>
						{documents.isPending && <SkeletonRows columns={4} />}
						{documents.data?.map((doc) => (
							<DocumentRow key={`${doc.id}-${doc.version}`} doc={doc} />
						))}
					</tbody>
				</table>
				{documents.data?.length === 0 && (
					<p className={styles.empty}>{m.adm_no_documents()}</p>
				)}
			</div>
		</div>
	);
}

function UploadForm() {
	const form = useRef<HTMLFormElement>(null);
	const queryClient = useQueryClient();
	const [title, setTitle] = useState("");
	const [file, setFile] = useState<File | null>(null);
	const upload = useMutation({
		mutationFn: async () => {
			const body = new FormData();
			body.append("file", file as File);
			body.append("title", title);
			const response = await fetch(`${apiBaseUrl}/api/admin/documents`, {
				method: "POST",
				body,
				credentials: "include",
				headers: { "X-Galo-Csrf": "1" },
			});
			if (!response.ok)
				throw new ApiError(
					response.status,
					await response.json().catch(() => ({})),
				);
		},
		onSuccess: async () => {
			form.current?.reset();
			setTitle("");
			setFile(null);
			await queryClient.invalidateQueries({ queryKey: ["documents"] });
		},
		meta: { success: m.adm_document_sent(), inlineError: true },
	});
	const error = upload.error instanceof ApiError ? upload.error : null;

	const submit = (event: FormEvent) => {
		event.preventDefault();
		upload.mutate();
	};

	return (
		<form ref={form} className={styles.card} onSubmit={submit}>
			<h2 className={styles.cardTitle}>{m.adm_send_document()}</h2>
			{error && (
				<Notice tone="error">
					{error.field("file") ?? error.field("title") ?? error.summary}
				</Notice>
			)}
			<div className={styles.form}>
				<Field label={m.adm_title()}>
					{(id) => (
						<input
							id={id}
							required
							maxLength={120}
							className={inputClass(false)}
							value={title}
							onChange={(e) => setTitle(e.target.value)}
						/>
					)}
				</Field>
				<Field label={m.adm_file()} hint={m.adm_file_hint()}>
					{(id) => (
						<input
							id={id}
							type="file"
							required
							accept="application/pdf,.docx,image/jpeg,image/png"
							className={inputClass(false)}
							onChange={(e) => setFile(e.target.files?.[0] ?? null)}
						/>
					)}
				</Field>
			</div>
			<div className={styles.actions}>
				<AdminButton
					type="submit"
					variant="primary"
					busy={upload.isPending}
					busyLabel={m.adm_sending()}
					disabled={!file}
				>
					{m.adm_send()}
				</AdminButton>
			</div>
		</form>
	);
}

function DocumentRow({ doc }: { doc: Schemas["ManageDocumentsItem"] }) {
	const queryClient = useQueryClient();
	const [values, setValues] = useState({
		title: doc.title,
		sortOrder: doc.sortOrder.toString(),
		isPublished: doc.isPublished,
	});
	const refresh = () =>
		queryClient.invalidateQueries({ queryKey: ["documents"] });
	const save = useMutation({
		mutationFn: () =>
			unwrap(
				api.PUT("/api/admin/documents/{id}", {
					params: { path: { id: doc.id } },
					body: {
						title: values.title,
						sortOrder: Number(values.sortOrder || 0),
						isPublished: values.isPublished,
						version: doc.version,
					},
				}),
			),
		onSuccess: refresh,
		meta: { success: m.adm_document_saved() },
	});
	const remove = useMutation({
		mutationFn: () =>
			unwrap(
				api.DELETE("/api/admin/documents/{id}", {
					params: { path: { id: doc.id } },
				}),
			),
		onSuccess: refresh,
		meta: { success: m.adm_document_deleted() },
	});

	return (
		<tr>
			<td>
				<input
					className={inputClass(false)}
					value={values.title}
					onChange={(e) => setValues({ ...values, title: e.target.value })}
					aria-label={m.adm_title()}
				/>
				<a
					href={`${apiBaseUrl}/api/admin/documents/${doc.id}/download`}
					className={styles.muted}
					style={{ fontSize: 13 }}
				>
					{doc.fileName} · {Math.ceil(doc.sizeBytes / 1024)} KB
				</a>
			</td>
			<td style={{ width: 90 }}>
				<input
					type="number"
					className={inputClass(false)}
					value={values.sortOrder}
					onChange={(e) => setValues({ ...values, sortOrder: e.target.value })}
					aria-label={m.adm_order()}
				/>
			</td>
			<td>
				<label className={styles.checkbox}>
					<input
						type="checkbox"
						checked={values.isPublished}
						onChange={(e) =>
							setValues({ ...values, isPublished: e.target.checked })
						}
					/>
					{m.adm_members_see()}
				</label>
			</td>
			<td>
				<div className={styles.actions}>
					<AdminButton
						busy={save.isPending}
						busyLabel={m.adm_saving()}
						onClick={() => save.mutate()}
					>
						{m.adm_save()}
					</AdminButton>
					<AdminButton
						variant="danger"
						busy={remove.isPending}
						busyLabel={m.adm_deleting()}
						onClick={() =>
							confirm(m.adm_confirm_delete_document()) && remove.mutate()
						}
					>
						{m.adm_delete()}
					</AdminButton>
				</div>
			</td>
		</tr>
	);
}
