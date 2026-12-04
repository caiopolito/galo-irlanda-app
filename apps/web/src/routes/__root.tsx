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
import { LegacyAnchor } from "#/components/layout/LegacyAnchor";
import { modernHref } from "#/lib/legacy-routes";
import { createQueryClient } from "#/lib/query-client";
import appCss from "../styles.css?url";

export const Route = createRootRoute({
	// Endereços antigos (ADR 0030): no servidor, um 301 de verdade.
	beforeLoad: ({ location }) => {
		const target = modernHref(location.href);
		if (target) throw redirect({ href: target, statusCode: 301 });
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
		<html lang="pt-BR">
			<head>
				<HeadContent />
			</head>
			<body>
				<QueryClientProvider client={queryClient}>
					<ProgressBar />
					<LegacyAnchor />
					{children}
					<Toaster />
				</QueryClientProvider>
				<Scripts />
			</body>
		</html>
	);
}
