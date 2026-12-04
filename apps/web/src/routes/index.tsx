import { createFileRoute } from "@tanstack/react-router";
import { SiteFooter } from "#/components/layout/SiteFooter";
import { SiteHeader } from "#/components/layout/SiteHeader";
import { externalLinks } from "#/config/links";
import { Notice } from "#/features/admin/ui/Notice";
import { Cities } from "#/features/landing/components/Cities";
import { DepartureBoard } from "#/features/landing/components/DepartureBoard";
import { Hero } from "#/features/landing/components/Hero";
import { MemberCta } from "#/features/landing/components/MemberCta";
import { News } from "#/features/landing/components/News";
import { NextMatch } from "#/features/landing/components/NextMatch";
import { PhotoWall } from "#/features/landing/components/PhotoWall";
import { Timeline } from "#/features/landing/components/Timeline";
import { api, unwrap } from "#/lib/api";
import { getLocale } from "#/lib/locale";
import { m } from "#/paraglide/messages.js";

export const Route = createFileRoute("/")({
	// Conteúdo editado no admin (GET /api/public/landing), lido na renderização da página.
	loader: () => unwrap(api.GET("/api/public/landing")),
	// Ir de seção em seção muda só o endereço: não precisa buscar tudo de novo.
	staleTime: 30_000,
	head: ({ loaderData }) => {
		const image = loaderData?.hero
			? `${loaderData.hero.baseUrl}1024.webp`
			: undefined;
		const title = m.home_title();
		const description = m.home_description();
		return {
			meta: [
				{ title },
				{ name: "description", content: description },
				{ property: "og:type", content: "website" },
				{
					property: "og:locale",
					content: getLocale() === "en" ? "en_IE" : "pt_BR",
				},
				{ property: "og:title", content: title },
				{ property: "og:description", content: description },
				...(image ? [{ property: "og:image", content: image }] : []),
			],
		};
	},
	component: Landing,
	errorComponent: LandingError,
});

function Landing() {
	const content = Route.useLoaderData();
	const external = externalLinks(content.settings);

	return (
		<>
			<SiteHeader />
			<main>
				<Hero photo={content.hero} nextMatch={content.nextMatch} />
				<DepartureBoard events={content.events} />
				{content.nextMatch && <NextMatch match={content.nextMatch} />}
				<Cities cities={content.cities} />
				<News news={content.news} />
				<PhotoWall photos={content.wallPhotos} />
				<Timeline milestones={content.milestones} />
				<MemberCta settings={content.settings} />
			</main>
			<SiteFooter external={external} />
		</>
	);
}

function LandingError() {
	return (
		<>
			<SiteHeader />
			<main
				style={{
					maxWidth: "var(--container-max)",
					margin: "0 auto",
					padding: "64px var(--gutter)",
				}}
			>
				<Notice tone="error">{m.home_error()}</Notice>
			</main>
			<SiteFooter />
		</>
	);
}
