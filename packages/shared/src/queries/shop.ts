import type { Schemas } from "@galo/api-client";
import { useMutation, useQuery } from "@tanstack/react-query";
import { unwrap } from "../api";
import { useApi } from "../api-context";

export const shopKeys = {
	products: ["shop", "products"] as const,
	orders: ["shop", "orders"] as const,
};

/** A vitrine, aberta sem login. */
export const useShopProducts = () => {
	const api = useApi();
	return useQuery({
		queryKey: shopKeys.products,
		queryFn: () => unwrap(api.GET("/api/public/shop/products")),
	});
};

/** Os pedidos pagos. `waitingFor` busca de novo até o pedido aparecer: o pagamento é confirmado pelo webhook. */
export const useMyOrders = (enabled = true, waitingFor?: string) => {
	const api = useApi();
	return useQuery({
		queryKey: shopKeys.orders,
		queryFn: () => unwrap(api.GET("/api/account/shop/orders")),
		enabled,
		staleTime: 0,
		refetchInterval: (query) =>
			waitingFor && !query.state.data?.some((o) => o.id === waitingFor)
				? 3000
				: false,
	});
};

export const useShopCheckout = () => {
	const api = useApi();
	return useMutation({
		mutationFn: (body: Schemas["StartShopCheckoutRequest"]) =>
			unwrap(api.POST("/api/account/shop/checkout", { body })),
		// A tela mostra o erro ao lado do botão.
		meta: { inlineError: true },
	});
};

/** Endereço de um Eircode. Falhou ou não achou: a pessoa digita. */
export const useAddressLookup = () => {
	const api = useApi();
	return useMutation({
		mutationFn: (eircode: string) =>
			unwrap(api.POST("/api/account/shop/address", { body: { eircode } })),
		meta: { inlineError: true },
	});
};
