import {
	keepPreviousData,
	useMutation,
	useQuery,
	useQueryClient,
} from "@tanstack/react-query";
import { createFileRoute } from "@tanstack/react-router";
import { type ChangeEvent, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { Spinner } from "#/components/feedback/Spinner";
import { StatusPill } from "#/components/ui/StatusPill";
import { PhotoEditor } from "#/features/admin/photos/PhotoEditor";
import styles from "#/features/admin/ui/admin.module.css";
import { CONSENT_BASIS, PHOTO_VISIBILITY } from "#/features/admin/ui/labels";
import { Notice } from "#/features/admin/ui/Notice";
import { PageHeader } from "#/features/admin/ui/PageHeader";
import { Pager } from "#/features/admin/ui/Pager";
import { ApiError, api, photoUrl, unwrap, uploadPhoto } from "#/lib/api";
import { cx } from "#/lib/cx";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/admin/photos")({ component: Photos });

function Photos() {
	const queryClient = useQueryClient();
	const [page, setPage] = useState(1);
	const [onlyWall, setOnlyWall] = useState(false);
	const [selected, setSelected] = useState<string | null>(null);

	const [progress, setProgress] = useState({ current: 0, total: 0 });

	const photos = useQuery({
		placeholderData: keepPreviousData,
		queryKey: ["photos", onlyWall, page],
		queryFn: () =>
			unwrap(
				api.GET("/api/admin/photos", {
					params: { query: { wall: onlyWall, Page: page, PageSize: 48 } },
				}),
			),
	});

	const upload = useMutation({
		mutationFn: async (files: File[]) => {
			const uploaded = [];
			for (const [index, file] of files.entries()) {
				setProgress({ current: index + 1, total: files.length });
				uploaded.push(await uploadPhoto(file));
			}
			return uploaded;
		},
		onSuccess: (uploaded) => {
			if (uploaded.length === 1) setSelected(uploaded[0].id);
		},
		// Mesmo com erro no meio do lote, as que subiram precisam aparecer.
		onSettled: () => queryClient.invalidateQueries({ queryKey: ["photos"] }),
		meta: {
			success: (_, files) => {
				const count = (files as File[]).length;
				return count === 1 ? m.adm_photo_sent() : m.adm_photos_sent({ count });
			},
			inlineError: true,
		},
	});
	const onFiles = (event: ChangeEvent<HTMLInputElement>) => {
		const files = Array.from(event.target.files ?? []);
		if (files.length > 0) upload.mutate(files);
		event.target.value = "";
	};

	return (
		<div className={styles.page}>
			<PageHeader
				title={m.adm_photos()}
				subtitle={m.adm_photos_sub()}
				actions={
					<label className={cx(styles.button, styles.primary)}>
						{upload.isPending ? (
							<>
								<Spinner />
								{m.adm_uploading({
									current: progress.current,
									total: progress.total,
								})}
							</>
						) : (
							m.adm_upload_photos()
						)}
						<input
							type="file"
							accept="image/jpeg,image/png,image/webp"
							multiple
							hidden
							onChange={onFiles}
							disabled={upload.isPending}
						/>
					</label>
				}
			/>
			{upload.isPending && (
				<progress
					className={styles.uploadProgress}
					max={progress.total}
					value={progress.current - 1}
					aria-label={m.adm_upload_progress_label()}
				/>
			)}
			{upload.isError && (
				<Notice tone="error">
					{upload.error instanceof ApiError
						? (upload.error.field("file") ?? upload.error.summary)
						: m.adm_upload_failed()}
				</Notice>
			)}
			<label className={styles.checkbox}>
				<input
					type="checkbox"
					checked={onlyWall}
					onChange={(e) => {
						setOnlyWall(e.target.checked);
						setPage(1);
					}}
				/>
				{m.adm_only_wall()}
			</label>

			<div className={styles.split}>
				<div className={styles.page}>
					{photos.isPending && <Skeleton />}
					{photos.isError && <LoadError query={photos} />}
					<div
						className={styles.photoGrid}
						aria-busy={photos.isPlaceholderData}
					>
						{photos.data?.items.map((photo) => (
							<button
								key={photo.id}
								type="button"
								className={cx(
									styles.photoTile,
									photo.id === selected && styles.photoTileSelected,
								)}
								onClick={() => setSelected(photo.id)}
							>
								<img
									src={photoUrl(photo.baseUrl)}
									alt=""
									className={styles.thumb}
									loading="lazy"
								/>
								<span className={styles.photoTileLabel}>
									{photo.title ?? m.adm_untitled()}
								</span>
								<span
									className={styles.badges}
									style={{ padding: "0 4px 6px" }}
								>
									<StatusPill
										tone={
											photo.visibility === "public" ? "confirmed" : "pending"
										}
										size="sm"
									>
										{PHOTO_VISIBILITY[photo.visibility]}
									</StatusPill>
									{photo.wallFeatured && (
										<StatusPill tone="boarding" size="sm">
											{m.adm_wall()}
										</StatusPill>
									)}
									{photo.consentBasis === "pending" && (
										<StatusPill tone="muted" size="sm">
											{CONSENT_BASIS.pending}
										</StatusPill>
									)}
								</span>
							</button>
						))}
					</div>
					{photos.data?.items.length === 0 && (
						<p className={styles.empty}>{m.adm_no_photos_here()}</p>
					)}
					{photos.data && (
						<Pager
							page={photos.data.page}
							pageSize={photos.data.pageSize}
							total={photos.data.total}
							onPage={setPage}
						/>
					)}
				</div>
				{selected && (
					<PhotoEditor id={selected} onClose={() => setSelected(null)} />
				)}
			</div>
		</div>
	);
}
