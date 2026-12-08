import type { Schemas } from "@galo/api-client";
import { useSyncExternalStore } from "react";

/** Limite da API por item. */
export const MAX_PER_ITEM = 10;

// A sacola vive só na memória: fechou o app, esvaziou. Preço e estoque quem decide é a API.
let cart: Readonly<Record<string, number>> = {};
const listeners = new Set<() => void>();

function set(next: Record<string, number>) {
	cart = next;
	for (const listener of listeners) listener();
}

export function setQuantity(variantId: string, quantity: number) {
	const { [variantId]: _, ...rest } = cart;
	const kept = Math.min(Math.max(quantity, 0), MAX_PER_ITEM);
	set(kept ? { ...rest, [variantId]: kept } : rest);
}

export const clearCart = () => set({});

export const useCart = () =>
	useSyncExternalStore(
		(listener) => {
			listeners.add(listener);
			return () => {
				listeners.delete(listener);
			};
		},
		() => cart,
	);

/** O que está na sacola e ainda à venda, com o nome e o preço da vitrine. */
export function cartLines(
	cartNow: Readonly<Record<string, number>>,
	shop: Schemas["ListShopProductsResponse"] | undefined,
) {
	return (shop?.products ?? []).flatMap((product) =>
		product.variants
			.filter((v) => v.available && cartNow[v.id])
			.map((variant) => ({ product, variant, quantity: cartNow[variant.id] })),
	);
}
