import { shopKeys } from "@galo/shared";
import { useQueryClient } from "@tanstack/react-query";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useEffect } from "react";
import { HandNote } from "#/components/ui/HandNote";
import { clearCart } from "#/features/shop/cart";
import { ShopPage } from "#/features/shop/ShopPage";
import styles from "#/features/shop/shop.module.css";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/thanks")({
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.shop_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: Thanks,
});

function Thanks() {
	const queryClient = useQueryClient();
	// Pagou: a sacola esvazia e o estoque da vitrine ficou velho.
	useEffect(() => {
		clearCart();
		void queryClient.invalidateQueries({ queryKey: shopKeys.products });
	}, [queryClient]);

	return (
		<ShopPage narrow>
			<HandNote underline>{m.shop_thanks_note()}</HandNote>
			<h1 className={styles.title}>{m.shop_thanks_title()}</h1>
			<p className={styles.text}>{m.shop_thanks_lead()}</p>
			<Link to="/shop/orders" className={styles.button}>
				{m.shop_my_orders()}
			</Link>
			<Link to="/shop" className={styles.link}>
				← {m.shop_back()}
			</Link>
		</ShopPage>
	);
}
