import type { Schemas } from "@galo/api-client";

/** Links fixos do site. Os externos vêm das Configurações do admin; sem valor, ficam âncoras provisórias. */
export const links = {
	memberArea: "/member",
	becomeMember: "/join",
	/** O convite do WhatsApp só aparece para quem tem conta (ADR 0027). */
	group: "/group",
	allNews: "#all-news",
	partnerPubs: "/#pubs",
};

export interface ExternalLinks {
	instagram: string;
	contact: string;
}

export function externalLinks(
	settings?: Schemas["GetLandingSiteLinks"],
): ExternalLinks {
	return {
		instagram: settings?.instagramUrl ?? "#instagram",
		contact: settings?.contactEmail
			? `mailto:${settings.contactEmail}`
			: "#contact",
	};
}
