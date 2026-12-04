// Gera src/paraglide antes de checar tipos e testar (o build do Vite gera sozinho).
import { compile } from "@inlang/paraglide-js";
import { paraglideOptions } from "../paraglide.config.mjs";

await compile(paraglideOptions);
