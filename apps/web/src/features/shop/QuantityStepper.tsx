import { m } from "#/paraglide/messages.js";
import { MAX_PER_ITEM, setQuantity } from "./cart";
import styles from "./shop.module.css";

/** Menos e mais de um item da sacola; chegando a zero, ele sai. */
export function QuantityStepper({
	variantId,
	name,
	quantity,
}: {
	variantId: string;
	name: string;
	quantity: number;
}) {
	return (
		<span className={styles.stepper}>
			<button
				type="button"
				className={styles.step}
				aria-label={m.shop_remove_one({ name })}
				onClick={() => setQuantity(variantId, quantity - 1)}
			>
				−
			</button>
			<span className={styles.count} aria-live="polite">
				{quantity}
			</span>
			<button
				type="button"
				className={styles.step}
				aria-label={m.shop_add_one({ name })}
				disabled={quantity >= MAX_PER_ITEM}
				onClick={() => setQuantity(variantId, quantity + 1)}
			>
				+
			</button>
		</span>
	);
}
