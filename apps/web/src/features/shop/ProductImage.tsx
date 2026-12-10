import { Placeholder } from "#/components/ui/Placeholder";
import { photoUrl } from "#/lib/api";
import { m } from "#/paraglide/messages.js";
import styles from "./shop.module.css";

/** A foto do produto, ou as listras enquanto não há uma. */
export function ProductImage({
	url,
	name,
	width,
	caption = true,
}: {
	url: string | null;
	name: string;
	width: 480 | 1024;
	caption?: boolean;
}) {
	return url ? (
		<img
			src={photoUrl(url, width)}
			alt={name}
			className={styles.photo}
			loading="lazy"
		/>
	) : (
		<Placeholder
			caption={caption ? m.shop_no_photo() : undefined}
			className={styles.photo}
		/>
	);
}
