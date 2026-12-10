import { useMyOrders } from "@galo/shared";
import { createFileRoute, Link } from "@tanstack/react-router";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { StatusPill } from "#/components/ui/StatusPill";
import { SignInRedirect } from "#/features/account/SignInRedirect";
import { useMe } from "#/features/admin/hooks/useMe";
import { formatDate } from "#/features/admin/ui/labels";
import { ORDER_STATUS, ORDER_TONE } from "#/features/shop/labels";
import { ShopPage } from "#/features/shop/ShopPage";
import styles from "#/features/shop/shop.module.css";
import { formatMoney } from "#/lib/money";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/orders")({
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.shop_orders_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: OrdersPage,
});

function OrdersPage() {
	const me = useMe();

	if (me.isPending) return <PageLoader />;
	if (me.data === null) return <SignInRedirect />;
	if (me.isError)
		return <LoadError query={me}>{m.api_unreachable()}</LoadError>;

	return (
		<ShopPage narrow>
			<Link to="/shop" className={styles.link}>
				← {m.shop_back()}
			</Link>
			<h1 className={styles.title}>{m.shop_my_orders()}</h1>
			<Orders />
		</ShopPage>
	);
}

function Orders() {
	const orders = useMyOrders();
	if (orders.isPending) return <PageLoader />;
	if (orders.isError) return <LoadError query={orders} />;
	if (orders.data.length === 0)
		return <p className={styles.text}>{m.shop_no_orders()}</p>;

	return orders.data.map((order) => (
		<section key={order.id} className={styles.panel}>
			<div className={styles.row}>
				<strong>
					{m.shop_order_number({
						number: order.number,
						date: formatDate(order.createdAt),
					})}
				</strong>
				<StatusPill tone={ORDER_TONE[order.status]} size="sm">
					{ORDER_STATUS[order.status]}
				</StatusPill>
			</div>
			{order.items.map((item) => (
				<div
					key={`${item.productName}-${item.variantLabel}`}
					className={styles.row}
				>
					<span>
						{item.quantity} × {item.productName} ({item.variantLabel})
					</span>
					<span className={styles.price}>
						{formatMoney(item.unitPriceCents * item.quantity)}
					</span>
				</div>
			))}
			{order.delivery === "post" && (
				<div className={styles.row}>
					<span>{m.shop_postage()}</span>
					<span className={styles.price}>
						{formatMoney(order.shippingCents)}
					</span>
				</div>
			)}
			<div className={styles.row}>
				<span className={styles.muted}>
					{order.delivery === "post" ? m.shop_by_post() : m.shop_pickup()}
				</span>
				<strong className={styles.price}>
					{formatMoney(order.totalCents)}
				</strong>
			</div>
		</section>
	));
}
