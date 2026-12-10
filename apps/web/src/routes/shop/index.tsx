import type { Schemas } from "@galo/api-client";
import { useShopProducts } from "@galo/shared";
import { createFileRoute, Link } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { useMe } from "#/features/admin/hooks/useMe";
import { Notice } from "#/features/admin/ui/Notice";
import { BagBar } from "#/features/shop/BagBar";
import { ProductImage } from "#/features/shop/ProductImage";
import { ShopPage } from "#/features/shop/ShopPage";
import styles from "#/features/shop/shop.module.css";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/")({
	// A sacola mora no navegador.
	ssr: false,
	// O Stripe volta com `?canceled=1` quando a pessoa desiste do pagamento.
	validateSearch: (
		search: Record<string, unknown>,
	): { canceled?: boolean } => ({
		canceled: search.canceled ? true : undefined,
	}),
	head: () => ({ meta: [{ title: m.shop_page_title() }] }),
	component: Shop,
});

function Shop() {
	const { canceled } = Route.useSearch();
	const me = useMe();
	const shop = useShopProducts();

	return (
		<ShopPage>
			<div className={styles.head}>
				<h1 className={styles.title}>{m.shop_title()}</h1>
				{me.data && (
					<Link to="/shop/orders" className={styles.link}>
						{m.shop_my_orders()}
					</Link>
				)}
			</div>
			{canceled && <Notice>{m.shop_unfinished()}</Notice>}
			{shop.isPending && <PageLoader />}
			{shop.isError && <LoadError query={shop} />}
			{shop.data?.products.length === 0 && (
				<p className={styles.text}>{m.shop_empty()}</p>
			)}
			<ul className={styles.grid}>
				{shop.data?.products.map((product) => (
					<li key={product.id}>
						<ProductCard product={product} />
					</li>
				))}
			</ul>
			<Link to="/shop/terms" className={styles.link}>
				{m.shop_terms()}
			</Link>
			<BagBar />
		</ShopPage>
	);
}

function ProductCard({
	product,
}: {
	product: Schemas["ListShopProductsItem"];
}) {
	const prices = product.variants.map((v) => v.priceCents);
	const lowest = formatMoney(Math.min(...prices));
	const available = product.variants.some((v) => v.available);
	return (
		<Link to="/shop/$id" params={{ id: product.id }} className={styles.card}>
			<ProductImage url={product.photoUrl} name={product.name} width={480} />
			<span className={styles.name}>{product.name}</span>
			<span className={styles.price}>
				{prices.some((p) => p !== prices[0])
					? m.shop_from_price({ price: lowest })
					: lowest}
			</span>
			{!available && (
				<span className={styles.muted}>
					{product.kind === "batch"
						? m.shop_orders_closed()
						: m.shop_sold_out()}
				</span>
			)}
		</Link>
	);
}
