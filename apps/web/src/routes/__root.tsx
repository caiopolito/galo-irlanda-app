import { ApiProvider } from "@galo/shared";
import { QueryClientProvider } from "@tanstack/react-query";
import {
	createRootRoute,
	HeadContent,
	redirect,
	Scripts,
} from "@tanstack/react-router";
import { useState } from "react";

import { ProgressBar } from "#/components/feedback/ProgressBar";
import { Toaster } from "#/components/feedback/Toaster";
import { AlternateLanguages } from "#/components/layout/AlternateLanguages";
import { LegacyAnchor } from "#/components/layout/LegacyAnchor";
import { LocaleSuggestion } from "#/components/layout/LocaleSuggestion";
import { api } from "#/lib/api";
import { modernHref } from "#/lib/legacy-routes";
import { getLocale, localePath } from "#/lib/locale";
import { createQueryClient } from "#/lib/query-client";
import appCss from "../styles.css?url";

export const Route = createRootRoute({
	// Endereços antigos (ADR 0030): no servidor, um 301 de verdade.
	beforeLoad: ({ location }) => {
		const target = modernHref(location.href);
		if (target) throw redirect({ href: localePath(target), statusCode: 301 });
	},
	head: () => ({
		meta: [
			{ charSet: "utf-8" },
			{ name: "viewport", content: "width=device-width, initial-scale=1" },
			{ name: "theme-color", content: "#121110" },
			{ title: "Galo Irlanda" },
			{
				name: "description",
				content:
					"Torcida de atleticanos na Irlanda. O Galo nunca joga sozinho.",
			},
		],
		links: [
			{ rel: "stylesheet", href: appCss },
			{ rel: "icon", type: "image/png", href: "/favicon.png" },
			{ rel: "apple-touch-icon", href: "/apple-touch-icon.png" },
		],
	}),
	shellComponent: RootDocument,
});

function RootDocument({ children }: { children: React.ReactNode }) {
	const [queryClient] = useState(createQueryClient);

	return (
		<html lang={getLocale()}>
			<head>
				<HeadContent />
				<AlternateLanguages />
			</head>
			<body>
				<ApiProvider client={api}>
					<QueryClientProvider client={queryClient}>
						<ProgressBar />
						<LegacyAnchor />
						<LocaleSuggestion />
						{children}
						<Toaster />
					</QueryClientProvider>
				</ApiProvider>
				<Scripts />
			</body>
		</html>
	);
}
