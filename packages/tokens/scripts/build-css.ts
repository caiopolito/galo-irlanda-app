// Gera o tokens.css do pacote a partir de src/tokens.ts e src/css.ts.
import { writeFileSync } from "node:fs";
import { renderCss } from "../src/css.ts";

writeFileSync(new URL("../tokens.css", import.meta.url), renderCss());
