import type { Schemas } from "@galo/api-client";
import { useShopProducts } from "@galo/shared";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { BagBar } from "#/features/shop/BagBar";
import { setQuantity, useCart } from "#/features/shop/cart";
import { ProductImage } from "#/features/shop/ProductImage";
import { QuantityStepper } from "#/features/shop/QuantityStepper";
import { ShopPage } from "#/features/shop/ShopPage";
import styles from "#/features/shop/shop.module.css";
import { formatMoney } from "#/lib/money";
import { formatDayMonth, formatDualTime } from "#/lib/time";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/$id")({
	ssr: false,
	head: () => ({ meta: [{ title: m.shop_page_title() }] }),
	component: ProductPage,
});

type Product = Schemas["ListShopProductsItem"];

function ProductPage() {
	const { id } = Route.useParams();
	const shop = useShopProducts();
	const product = shop.data?.products.find((p) => p.id === id);

	return (
		<ShopPage>
			<Link to="/shop" className={styles.link}>
				← {m.shop_back()}
			</Link>
			{shop.isPending && <PageLoader />}
			{shop.isError && <LoadError query={shop} />}
			{shop.data && !product && (
				<p className={styles.text}>{m.shop_product_gone()}</p>
			)}
			{product && <Details key={product.id} product={product} />}
			<BagBar />
		</ShopPage>
	);
}

function Details({ product }: { product: Product }) {
	// Com mais de um tamanho nada vem escolhido: ninguém leva o errado sem ver.
	const [chosen, setChosen] = useState<string | null>(null);
	const sizes = product.variants.length > 1;
	const variant = sizes
		? product.variants.find((v) => v.id === chosen)
		: product.variants[0];
	const shown = variant ?? product.variants[0];
	const available = product.variants.some((v) => v.available);

	return (
		<div className={styles.product}>
			<ProductImage url={product.photoUrl} name={product.name} width={1024} />
			<div className={styles.details}>
				<h1 className={styles.title}>{product.name}</h1>
				<p className={styles.bigPrice}>
					{formatMoney(shown.priceCents)}
					{product.memberDiscountPercent > 0 && (
						<span className={styles.member}>
							{m.shop_member_price({
								price: formatMoney(shown.memberPriceCents),
							})}
						</span>
					)}
				</p>
				{product.description && (
					<p className={styles.text}>{product.description}</p>
				)}
				{product.kind === "batch" && <BatchNote batch={product.batch} />}
				{available && sizes && (
					<fieldset className={styles.options}>
						<legend>{m.shop_size()}</legend>
						{product.variants.map((v) => (
							<label key={v.id} className={styles.option}>
								<input
									type="radio"
									name="size"
									checked={v.id === chosen}
									disabled={!v.available}
									onChange={() => setChosen(v.id)}
								/>
								{v.label}
							</label>
						))}
					</fieldset>
				)}
				{available ? (
					<AddToBag variant={variant} />
				) : (
					product.kind === "stock" && (
						<p className={styles.bigPrice}>{m.shop_sold_out()}</p>
					)
				)}
			</div>
		</div>
	);
}

function BatchNote({ batch }: { batch: Product["batch"] }) {
	if (!batch) return <p className={styles.muted}>{m.shop_batch_closed()}</p>;
	const closes = new Date(batch.closesAt);
	return (
		<p className={styles.muted}>
			{m.shop_batch_open({
				closes: `${formatDayMonth(closes, "dublin")}, ${formatDualTime(closes)}`,
				ordered: batch.ordered,
				minimum: batch.minimumQuantity,
			})}
		</p>
	);
}

/** "Pôr na sacola" e, depois, quantos do tamanho escolhido já estão lá. */
function AddToBag({
	variant,
}: {
	variant: Product["variants"][number] | undefined;
}) {
	const cart = useCart();
	const quantity = variant ? (cart[variant.id] ?? 0) : 0;
	if (!variant || quantity === 0)
		return (
			<button
				type="button"
				className={styles.button}
				disabled={!variant}
				onClick={() => variant && setQuantity(variant.id, 1)}
			>
				{variant ? m.shop_add_to_bag() : m.shop_choose_size()}
			</button>
		);
	return (
		<div className={styles.line}>
			<strong>{m.shop_in_your_bag()}</strong>
			<QuantityStepper
				variantId={variant.id}
				name={variant.label}
				quantity={quantity}
			/>
		</div>
	);
}
