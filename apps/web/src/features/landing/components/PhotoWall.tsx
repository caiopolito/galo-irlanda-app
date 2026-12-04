import { HandNote } from "#/components/ui/HandNote";
import { Photo } from "#/components/ui/Photo";
import { SectionHeader } from "#/components/ui/SectionHeader";
import type { LandingContent } from "../types";
import styles from "./PhotoWall.module.css";

export function PhotoWall({
	photos,
}: {
	photos: LandingContent["wallPhotos"];
}) {
	return (
		<section
			id="photos"
			className={styles.section}
			aria-labelledby="photos-title"
		>
			<div className={styles.inner}>
				<SectionHeader
					id="photos-title"
					title="Bagagem de mão"
					subtitle="As fotos de cada madrugada. Mande as suas no grupo."
					aside={<HandNote>foto tremida também vale</HandNote>}
				/>
				{/* A seção fica mesmo vazia: o menu "Fotos" precisa ter para onde ir. */}
				{photos.length === 0 && (
					<p className={styles.empty}>Nenhuma foto no mural ainda.</p>
				)}
				<ul className={styles.grid}>
					{photos.map((item) => (
						<li key={item.photo.baseUrl}>
							<figure className={styles.figure}>
								<Photo
									photo={item.photo}
									sizes="(min-width: 960px) 280px, 50vw"
									className={styles.photo}
								/>
								{(item.title || item.caption) && (
									<figcaption className={styles.caption}>
										{item.title && <strong>{item.title}</strong>} {item.caption}
									</figcaption>
								)}
							</figure>
						</li>
					))}
				</ul>
			</div>
		</section>
	);
}
