import type { Schemas } from "@galo/api-client";
import { intlLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";

export const EVENT_KIND: Record<Schemas["EventKind"], string> = {
	get match() {
		return m.adm_match();
	},
	get meetup() {
		return m.adm_meetup();
	},
};

export const EVENT_STATUS: Record<Schemas["EventStatus"], string> = {
	get scheduled() {
		return m.adm_unconfirmed();
	},
	get voting() {
		return m.adm_voting();
	},
	get confirmed() {
		return m.adm_confirmed();
	},
	get postponed() {
		return m.adm_postponed();
	},
	get cancelled() {
		return m.adm_cancelled();
	},
};

export const POST_STATUS: Record<Schemas["PostStatus"], string> = {
	get draft() {
		return m.adm_draft();
	},
	get published() {
		return m.adm_published_f();
	},
	get archived() {
		return m.adm_archived();
	},
};

export const PHOTO_VISIBILITY: Record<Schemas["PhotoVisibility"], string> = {
	get public() {
		return m.adm_vis_public();
	},
	get members() {
		return m.adm_vis_members();
	},
	get private() {
		return m.adm_vis_private();
	},
};

export const CONSENT_BASIS: Record<Schemas["ConsentBasis"], string> = {
	get pending() {
		return m.adm_consent_pending();
	},
	get no_identifiable_people() {
		return m.adm_consent_nobody();
	},
	get consent_recorded() {
		return m.adm_consent_recorded();
	},
	get withdrawn() {
		return m.adm_consent_withdrawn();
	},
};

export const ROLE: Record<string, string> = {
	get admin() {
		return m.adm_role_admin();
	},
	get editor() {
		return m.adm_role_editor();
	},
	get member() {
		return m.adm_member();
	},
	get socio() {
		return m.adm_member();
	},
};

export function formatDate(iso: string) {
	return new Intl.DateTimeFormat(intlLocale(), {
		timeZone: "Europe/Dublin",
		dateStyle: "short",
	}).format(new Date(iso));
}

export function formatDateTime(iso: string) {
	return new Intl.DateTimeFormat(intlLocale(), {
		timeZone: "Europe/Dublin",
		dateStyle: "short",
		timeStyle: "short",
	}).format(new Date(iso));
}
