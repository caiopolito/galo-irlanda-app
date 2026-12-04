import { cloudflare } from "@cloudflare/vite-plugin";
import { paraglideVitePlugin } from "@inlang/paraglide-js";
import { tanstackStart } from "@tanstack/react-start/plugin/vite";
import viteReact from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import { paraglideOptions } from "./paraglide.config.mjs";

const config = defineConfig({
	resolve: { tsconfigPaths: true },
	// Em desenvolvimento, /api vai para a API .NET: mesmo endereço, sem CORS.
	server: {
		proxy: { "/api": "http://localhost:5137" },
	},
	plugins: [
		paraglideVitePlugin(paraglideOptions),
		cloudflare({ viteEnvironment: { name: "ssr" } }),
		tanstackStart(),
		viteReact(),
	],
});

export default config;
