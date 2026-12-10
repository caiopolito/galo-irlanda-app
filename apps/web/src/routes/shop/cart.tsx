import type { Schemas } from "@galo/api-client";
import {
	fullEircode,
	shippingCents,
	useAddressLookup,
	useShopCheckout,
	useShopProducts,
} from "@galo/shared";
import { createFileRoute, Link } from "@tanstack/react-router";
import { type FormEvent, useRef, useState } from "react";
import { LoadError } from "#/components/feedback/LoadError";
import { PageLoader } from "#/components/feedback/PageLoader";
import { useMe } from "#/features/admin/hooks/useMe";
import { AdminButton } from "#/features/admin/ui/AdminButton";
import { Field, inputClass } from "#/features/admin/ui/Field";
import { Notice } from "#/features/admin/ui/Notice";
import {
	type CartLine,
	cartLines,
	cartTotal,
	lineName,
	setQuantity,
	useCart,
} from "#/features/shop/cart";
import { ProductImage } from "#/features/shop/ProductImage";
import { QuantityStepper } from "#/features/shop/QuantityStepper";
import { ShopPage } from "#/features/shop/ShopPage";
import styles from "#/features/shop/shop.module.css";
import { ApiError, errorMessage } from "#/lib/api";
import { formatMoney } from "#/lib/money";
import { useLeaving } from "#/lib/use-leaving";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/shop/cart")({
	ssr: false,
	head: () => ({
		meta: [
			{ title: m.shop_bag_page_title() },
			{ name: "robots", content: "noindex" },
		],
	}),
	component: CartPage,
});

function CartPage() {
	const shop = useShopProducts();
	const lines = cartLines(useCart(), shop.data);

	return (
		<ShopPage narrow>
			<Link to="/shop" className={styles.link}>
				← {m.shop_back()}
			</Link>
			<h1 className={styles.title}>{m.shop_bag()}</h1>
			{shop.isPending && <PageLoader />}
			{shop.isError && <LoadError query={shop} />}
			{shop.data &&
				(lines.length === 0 ? (
					<p className={styles.text}>{m.shop_bag_empty()}</p>
				) : (
					<>
						{lines.map((line) => (
							<Item key={line.variant.id} line={line} />
						))}
						<Checkout shop={shop.data} lines={lines} />
					</>
				))}
		</ShopPage>
	);
}

function Item({ line }: { line: CartLine }) {
	const { product, variant, quantity } = line;
	const name = lineName(line);
	return (
		<div className={styles.item}>
			<div className={styles.thumb}>
				<ProductImage
					url={product.photoUrl}
					name={product.name}
					width={480}
					caption={false}
				/>
			</div>
			<div className={styles.grow}>
				<Link
					to="/shop/$id"
					params={{ id: product.id }}
					className={styles.name}
				>
					{name}
				</Link>
				<div className={styles.price}>
					{formatMoney(variant.priceCents * quantity)}
				</div>
				<button
					type="button"
					className={styles.remove}
					aria-label={m.shop_remove_item({ name })}
					onClick={() => setQuantity(variant.id, 0)}
				>
					{m.shop_remove()}
				</button>
			</div>
			<QuantityStepper variantId={variant.id} name={name} quantity={quantity} />
		</div>
	);
}

const EMPTY_ADDRESS = {
	eircode: "",
	name: "",
	line1: "",
	line2: "",
	town: "",
	county: "",
};

const ADDRESS_FIELDS = [
	{
		key: "name",
		label: m.shop_address_name,
		autoComplete: "name",
		max: 120,
	},
	{
		key: "line1",
		label: m.shop_address_line1,
		autoComplete: "address-line1",
		max: 120,
	},
	{
		key: "line2",
		label: m.shop_address_line2,
		autoComplete: "address-line2",
		max: 120,
	},
	{
		key: "town",
		label: m.shop_town,
		autoComplete: "address-level2",
		max: 60,
	},
	{
		key: "county",
		label: m.shop_county,
		autoComplete: "address-level1",
		max: 30,
	},
] as const;

/** Retirada ou correio e a ida para o pagamento no Stripe. O total com desconto de sócio é da API. */
function Checkout({
	shop,
	lines,
}: {
	shop: Schemas["ListShopProductsResponse"];
	lines: CartLine[];
}) {
	const me = useMe();
	const [delivery, setDelivery] = useState<Schemas["DeliveryMethod"]>("pickup");
	const [address, setAddress] = useState(EMPTY_ADDRESS);
	const checkout = useShopCheckout();
	const lookup = useAddressLookup();
	const [leaving, leaveTo] = useLeaving();
	// O último Eircode buscado: não repete a busca (que custa) e descarta resposta atrasada.
	const asked = useRef<string | null>(null);
	const error = checkout.error instanceof ApiError ? checkout.error : null;

	const shipping = shippingCents(
		shop.shippingRates,
		shop.packagingGrams,
		lines.map((l) => ({
			weightGrams: l.product.weightGrams,
			quantity: l.quantity,
		})),
	);
	// Pesado demais para o correio: fica a retirada, mesmo que o correio estivesse marcado.
	const posting = delivery === "post" && shipping !== null;
	const postage = posting ? shipping : 0;
	const discounted = lines.some((l) => l.product.memberDiscountPercent > 0);

	const typeEircode = (value: string) => {
		setAddress((a) => ({ ...a, eircode: value }));
		const eircode = fullEircode(value);
		if (!me.data || !eircode || eircode === asked.current) return;
		asked.current = eircode;
		lookup.mutate(eircode, {
			onSuccess: (found) => {
				if (asked.current !== eircode) return;
				// O que veio entra; o que não veio fica como a pessoa deixou.
				setAddress((a) => ({
					...a,
					eircode,
					line1: found.line1 ?? a.line1,
					line2: found.line2 ?? a.line2,
					town: found.town ?? a.town,
					county: found.county ?? a.county,
				}));
			},
		});
	};

	const pay = (event: FormEvent) => {
		event.preventDefault();
		checkout.mutate(
			{
				items: lines.map((l) => ({
					variantId: l.variant.id,
					quantity: l.quantity,
				})),
				delivery: posting ? "post" : "pickup",
				address: posting ? address : null,
			},
			{ onSuccess: (order) => leaveTo(order.checkoutUrl) },
		);
	};

	const eircodeHint = lookup.isPending
		? m.shop_address_searching()
		: lookup.isSuccess
			? // Muitas vezes a AWS só sabe a rua: o número a pessoa põe.
				/\d/.test(lookup.data.line1 ?? "")
				? m.shop_address_found()
				: m.shop_address_add_number()
			: lookup.isError
				? m.shop_address_not_found()
				: m.shop_eircode_hint();

	return (
		<form
			className={styles.details}
			style={{ alignItems: "stretch" }}
			onSubmit={pay}
		>
			<fieldset className={styles.options} style={{ display: "grid" }}>
				<legend>{m.shop_delivery()}</legend>
				<Choice
					label={m.shop_pickup()}
					detail={m.shop_pickup_detail()}
					checked={!posting}
					onChange={() => setDelivery("pickup")}
				/>
				{shipping !== null && (
					<Choice
						label={m.shop_post({ price: formatMoney(shipping) })}
						detail={m.shop_post_detail()}
						checked={posting}
						onChange={() => setDelivery("post")}
					/>
				)}
				{shipping === null && shop.shippingRates.length > 0 && (
					<p className={styles.muted}>{m.shop_too_heavy()}</p>
				)}
			</fieldset>

			{posting && (
				<>
					<Field
						label="Eircode"
						hint={eircodeHint}
						error={error?.field("eircode")}
					>
						{(id, invalid) => (
							<input
								id={id}
								required
								autoComplete="postal-code"
								autoCapitalize="characters"
								className={inputClass(invalid)}
								value={address.eircode}
								onChange={(e) => typeEircode(e.target.value)}
							/>
						)}
					</Field>
					{ADDRESS_FIELDS.map((field) => (
						<Field
							key={field.key}
							label={field.label()}
							error={error?.field(field.key)}
						>
							{(id, invalid) => (
								<input
									id={id}
									required={field.key !== "line2"}
									maxLength={field.max}
									autoComplete={field.autoComplete}
									className={inputClass(invalid)}
									value={address[field.key]}
									onChange={(e) =>
										setAddress((a) => ({ ...a, [field.key]: e.target.value }))
									}
								/>
							)}
						</Field>
					))}
				</>
			)}

			<div className={styles.panel}>
				{posting && (
					<div className={styles.row}>
						<span>{m.shop_postage()}</span>
						<span className={styles.price}>{formatMoney(postage)}</span>
					</div>
				)}
				<div className={styles.total}>
					<span>{m.shop_total()}</span>
					<span className={styles.price}>
						{formatMoney(cartTotal(lines) + postage)}
					</span>
				</div>
				{discounted && <p className={styles.muted}>{m.shop_discount_note()}</p>}
				<p className={styles.muted}>
					{m.shop_pay_note()} <Link to="/shop/terms">{m.shop_terms()}</Link>
				</p>
			</div>

			{checkout.isError && (
				<Notice tone="error">
					{error?.field("items") ??
						error?.field("delivery") ??
						errorMessage(checkout.error)}
				</Notice>
			)}
			{me.data ? (
				<AdminButton
					type="submit"
					variant="primary"
					busy={checkout.isPending || leaving}
					busyLabel={m.shop_opening_payment()}
				>
					{m.shop_pay()}
				</AdminButton>
			) : (
				me.data === null && (
					<>
						<p className={styles.text}>{m.shop_account_to_buy()}</p>
						<Link
							to="/sign-in"
							search={{ returnTo: "/shop/cart" }}
							className={styles.button}
						>
							{m.sign_in()}
						</Link>
					</>
				)
			)}
		</form>
	);
}

function Choice({
	label,
	detail,
	checked,
	onChange,
}: {
	label: string;
	detail: string;
	checked: boolean;
	onChange: () => void;
}) {
	return (
		<label className={styles.choice}>
			<input
				type="radio"
				name="delivery"
				checked={checked}
				onChange={onChange}
			/>
			<span>
				<strong>{label}</strong>
				<span className={styles.muted}>{detail}</span>
			</span>
		</label>
	);
}
