import { memberKeys } from "@galo/shared";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { LoadError } from "#/components/feedback/LoadError";
import { Skeleton } from "#/components/feedback/Skeleton";
import { api, apiBaseUrl, photoUrl, unwrap } from "#/lib/api";
import { localePath } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";
import styles from "../member.module.css";

export function Benefits() {
	const benefits = useQuery({
		queryKey: memberKeys.benefits,
		queryFn: () => unwrap(api.GET("/api/member/benefits")),
	});
	return (
		<section
			id="benefits"
			style={{ display: "flex", flexDirection: "column", gap: 16 }}
		>
			<h2 className={styles.h2}>{m.me_your_benefits()}</h2>
			{benefits.isPending && <Skeleton />}
			{benefits.isError && <LoadError query={benefits} />}
			{/* A seção fica mesmo vazia: o menu "Benefícios" precisa ter para onde ir. */}
			{benefits.data?.length === 0 && (
				<p className={styles.text}>{m.me_no_benefits()}</p>
			)}
			<div className={styles.benefits}>
				{benefits.data?.map((benefit) => (
					<div key={benefit.id} className={styles.benefit}>
						<span
							className={`${styles.benefitHeadline} ${benefit.highlight ? styles.benefitHighlight : ""}`}
						>
							{benefit.headline}
						</span>
						<strong>{benefit.title}</strong>
						{benefit.description && (
							<span className={styles.muted} style={{ fontSize: 14 }}>
								{benefit.description}
							</span>
						)}
					</div>
				))}
			</div>
		</section>
	);
}

export function TaggedPhotos() {
	const queryClient = useQueryClient();
	const photos = useQuery({
		queryKey: memberKeys.photos,
		queryFn: () => unwrap(api.GET("/api/member/photos")),
	});
	const untag = useMutation({
		mutationFn: (photoId: string) =>
			unwrap(
				api.DELETE("/api/member/photos/{photoId}/tag", {
					params: { path: { photoId } },
				}),
			),
		onSuccess: () =>
			queryClient.invalidateQueries({ queryKey: memberKeys.photos }),
		meta: { success: m.me_tag_removed() },
	});

	return (
		<section
			style={{ display: "flex", flexDirection: "column", gap: 14, minWidth: 0 }}
		>
			<div className={styles.sectionHead}>
				<h2 className={styles.h2}>{m.me_photos()}</h2>
				{photos.data && (
					<span className={styles.muted}>
						{m.me_photos_total({ count: photos.data.total })}
					</span>
				)}
			</div>
			{photos.isPending && <Skeleton />}
			{photos.isError && <LoadError query={photos} />}
			{photos.data?.total === 0 ? (
				<p className={styles.text}>{m.me_no_photos()}</p>
			) : (
				<div className={styles.photos}>
					{photos.data?.photos.map((photo) => (
						<div key={photo.id} className={styles.photoItem}>
							<img
								src={photoUrl(photo.baseUrl)}
								alt={photo.altText ?? ""}
								loading="lazy"
							/>
							<button
								type="button"
								className={styles.untag}
								disabled={untag.isPending}
								onClick={() => untag.mutate(photo.id)}
							>
								{untag.isPending && untag.variables === photo.id
									? m.me_untagging()
									: m.me_untag()}
							</button>
						</div>
					))}
				</div>
			)}
		</section>
	);
}

export function Documents() {
	const documents = useQuery({
		queryKey: memberKeys.documents,
		queryFn: () => unwrap(api.GET("/api/member/documents")),
	});

	return (
		<section className={styles.panel}>
			<h2 className={styles.h2}>{m.me_documents()}</h2>
			{documents.isPending && <Skeleton />}
			{documents.isError && <LoadError query={documents} />}
			{documents.data?.length === 0 ? (
				<p className={styles.text}>{m.me_no_documents()}</p>
			) : (
				<ul className={styles.docs}>
					{documents.data?.map((doc) => (
						<li key={doc.id}>
							<a href={`${apiBaseUrl}/api/member/documents/${doc.id}/download`}>
								<span>{doc.title}</span>
								<span aria-hidden="true">↓</span>
							</a>
						</li>
					))}
				</ul>
			)}
		</section>
	);
}

export function Invite({
	referralCode,
	referrals,
}: {
	referralCode: string;
	referrals: number;
}) {
	const origin = typeof window !== "undefined" ? window.location.origin : "";
	const message = m.me_invite_message({
		url: `${origin}${localePath(`/join?ref=${referralCode}`)}`,
	});

	return (
		<section className={styles.invite}>
			<div
				style={{
					display: "flex",
					flexDirection: "column",
					gap: 6,
					maxWidth: 620,
				}}
			>
				<h2 className={styles.h2}>{m.me_invite_title()}</h2>
				<p className={styles.text}>
					{m.me_invite_text()}
					{referrals === 1 && ` ${m.me_brought_one({ count: referrals })}`}
					{referrals > 1 && ` ${m.me_brought_many({ count: referrals })}`}
				</p>
			</div>
			<a
				href={`https://wa.me/?text=${encodeURIComponent(message)}`}
				target="_blank"
				rel="noreferrer"
				className={`${styles.btn} ${styles.btnAmber}`}
			>
				{m.me_invite_send()}
			</a>
		</section>
	);
}
