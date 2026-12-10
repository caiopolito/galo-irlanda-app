import type { Schemas } from "@galo/api-client";
import type { StatusTone } from "#/components/ui/StatusPill";
import { m } from "#/paraglide/messages.js";

export const ORDER_STATUS: Record<Schemas["OrderStatus"], string> = {
	get pending() {
		return m.shop_status_pending();
	},
	get paid() {
		return m.shop_status_paid();
	},
	get fulfilled() {
		return m.shop_status_fulfilled();
	},
	get expired() {
		return m.shop_status_expired();
	},
	get refunded() {
		return m.shop_status_refunded();
	},
};

export const ORDER_TONE: Record<Schemas["OrderStatus"], StatusTone> = {
	pending: "pending",
	paid: "boarding",
	fulfilled: "confirmed",
	expired: "muted",
	refunded: "muted",
};
