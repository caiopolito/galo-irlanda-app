import type { Schemas } from "@galo/api-client";
import { useSyncExternalStore } from "react";

/** Limite da API por item. */
export const MAX_PER_ITEM = 10;

export type Cart = Readonly<Record<string, number>>;

const KEY = "galo.cart";
const EMPTY: Cart = {};
const listeners = new Set<() => void>();
let cart: Cart | null = null;

/** O que estava guardado, sem confiar no formato. */
export function parseCart(text: string | null): Cart {
	try {
		const value: unknown = JSON.parse(text ?? "{}");
		if (!value || typeof value !== "object") return EMPTY;
		return Object.fromEntries(
			Object.entries(value).filter(
				(entry): entry is [string, number] =>
					Number.isInteger(entry[1]) &&
					(entry[1] as number) > 0 &&
					(entry[1] as number) <= MAX_PER_ITEM,
			),
		);
	} catch {
		return EMPTY;
	}
}

/** A sacola com a quantidade nova; zero tira o item. */
export function withQuantity(
	current: Cart,
	variantId: string,
	quantity: number,
): Cart {
	const { [variantId]: _, ...rest } = current;
	const kept = Math.min(Math.max(quantity, 0), MAX_PER_ITEM);
	return kept ? { ...rest, [variantId]: kept } : rest;
}

// Fica no navegador para sobreviver à ida ao Stripe e à entrada por e-mail. Preço e estoque quem
// decide é a API.
function read(): Cart {
	if (cart) return cart;
	try {
		cart = parseCart(localStorage.getItem(KEY));
	} catch {
		cart = EMPTY;
	}
	return cart;
}

function write(next: Cart) {
	cart = next;
	try {
		localStorage.setItem(KEY, JSON.stringify(next));
	} catch {
		// Navegação privada: a sacola vale só enquanto a página estiver aberta.
	}
	for (const listener of listeners) listener();
}

export const setQuantity = (variantId: string, quantity: number) =>
	write(withQuantity(read(), variantId, quantity));

export const clearCart = () => write(EMPTY);

function subscribe(listener: () => void) {
	listeners.add(listener);
	// Outra aba mexeu na sacola.
	const changed = (event: StorageEvent) => {
		if (event.key !== KEY) return;
		cart = null;
		listener();
	};
	window.addEventListener("storage", changed);
	return () => {
		listeners.delete(listener);
		window.removeEventListener("storage", changed);
	};
}

export const useCart = () => useSyncExternalStore(subscribe, read, () => EMPTY);

/** O que está na sacola e ainda à venda, com o nome e o preço da vitrine. */
export function cartLines(
	current: Cart,
	shop: Schemas["ListShopProductsResponse"] | undefined,
) {
	return (shop?.products ?? []).flatMap((product) =>
		product.variants
			.filter((v) => v.available && current[v.id])
			.map((variant) => ({ product, variant, quantity: current[variant.id] })),
	);
}

export type CartLine = ReturnType<typeof cartLines>[number];

export const cartTotal = (lines: readonly CartLine[]) =>
	lines.reduce((sum, l) => sum + l.variant.priceCents * l.quantity, 0);

/** Produto sem tamanhos não precisa repetir o nome da única opção. */
export const lineName = ({ product, variant }: CartLine) =>
	product.variants.length > 1
		? `${product.name} (${variant.label})`
		: product.name;
