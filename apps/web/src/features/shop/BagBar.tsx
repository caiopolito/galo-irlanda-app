import { useShopProducts } from "@galo/shared";
import { Link } from "@tanstack/react-router";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";
import { cartLines, cartTotal, useCart } from "./cart";
import styles from "./shop.module.css";

/** "Ver sacola", presa embaixo enquanto houver algo nela. */
export function BagBar() {
	const shop = useShopProducts();
	const lines = cartLines(useCart(), shop.data);
	if (lines.length === 0) return null;
	return (
		<Link to="/shop/cart" className={`${styles.button} ${styles.bagBar}`}>
			{m.shop_view_bag({
				count: lines.reduce((sum, l) => sum + l.quantity, 0),
				total: formatMoney(cartTotal(lines)),
			})}
		</Link>
	);
}
