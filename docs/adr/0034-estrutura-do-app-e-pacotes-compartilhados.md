# 0034. Estrutura do app e pacotes compartilhados

- Status: Aceito
- Data: 2026-12-04

## Contexto
O app nativo ([ADR 0033](0033-app-nativo-da-area-do-socio.md)) desenha componentes nativos e o site desenha HTML com CSS Modules e SSR na Cloudflare ([ADR 0002](0002-frontend-tanstack-start.md)): a camada visual não se reaproveita. Dados, tipos, regras de horário e textos, sim. Projetos abertos usam quatro arranjos: repositórios separados (Mattermost, Rocket.Chat), monorepo com UIs separadas e pacotes comuns (Immich, create-t3-turbo), código universal com react-native-web (Bluesky, Expensify) e casca nativa do site (Capacitor). O web e o app vão ser feitos em paralelo e não podem se atrapalhar. Complementa o [ADR 0001](0001-monorepo.md).

## Decisão
- **Monorepo com UIs separadas**: `apps/mobile` (Expo + Expo Router) ao lado de `apps/web`, que não muda de stack. Código universal e casca de WebView descartados: exigiriam reescrever o site ou arriscariam a revisão da Apple.
- **Pacotes compartilhados** (npm workspaces, sem Nx/Turbo):
  - `packages/api-client` (já existe): client e tipos gerados do OpenAPI.
  - `packages/shared` (`@galo/shared`): só código sem DOM e sem API nativa: `ApiError`, `unwrap`, client injetado por `ApiProvider`/`useApi`, chaves de query e hooks do TanStack Query, horário Dublin/Brasília ([ADR 0009](0009-fuso-horario-utc.md)), dinheiro, telefone ([ADR 0029](0029-telefone-com-codigo-do-pais.md)). O idioma entra de fora: cada app informa o `Intl` (`setIntlLocale`) e os textos de erro (`setApiErrorTexts`), e regra que gera texto devolve um código (ex.: `phoneLengthProblem`) que cada app traduz.
  - **Textos traduzidos** ([ADR 0031](0031-site-em-portugues-e-ingles.md)) continuam em `apps/web/messages` por enquanto. Quando o app começar, os catálogos que ele usar vão para os pacotes, depois de conferir se o Paraglide roda no Metro/Hermes (senão, o app lê os mesmos JSON com outra biblioteca); os textos continuam num lugar só.
  - `packages/tokens` (`@galo/tokens`): fonte única dos tokens de design; gera o `tokens.css` do web (commitado, com teste de sincronia) e exporta o objeto usado pelo app.
- **Biome e `tsconfig` base na raiz**, valendo para todos os workspaces. Uma versão só de React em todo o repositório.
- **Fundação antes das features**: um PR só de estrutura (pacotes, tokens, configuração na raiz, CI), sem mudar comportamento. O esqueleto do `apps/mobile` entra quando o app começar ([ADR 0033](0033-app-nativo-da-area-do-socio.md)), junto com o que a API precisa para ele ([ADR 0035](0035-sessao-no-app-nativo.md), versão mínima).
- **Regras para as trilhas não se atrapalharem**:
  - `apps/web` e `apps/mobile` têm donos separados; `packages/*` muda em PRs pequenos, com os dois apps compilando no CI.
  - A API muda **só de forma aditiva**; remoção em expandir → contrair ([ADR 0015](0015-convencoes-modelo-de-dados.md)), depois de a versão mínima do app (`GET /api/public/app-config`) deixar de usar o que sai.
  - O app usa só os nomes novos da API ([ADR 0030](0030-rotas-e-nomes-em-ingles.md)); os prefixos `/api/socio` e `/api/conta` já saíram.
  - Arquivos gerados (`schema.d.ts`, `routeTree.gen.ts`, `package-lock.json`, snapshot das migrations) não se resolvem na mão: em conflito, fica o da `main` e gera-se de novo.
- **CI**: `ci.yml` ganha checagens dos pacotes (Biome, tsc, testes) e, quando existir, do app. Builds de iOS e envio à loja pelo EAS, fora do GitHub Actions.

## Consequências
- Cada tela do sócio é escrita duas vezes, mas buscando os mesmos dados pelos mesmos hooks.
- Lógica sem DOM nova nasce em `packages/shared`, não em `apps/web/src/lib`; o `CLAUDE.md` passa a dizer isso.
- O `tokens.css` deixa de ser editado à mão; token novo entra em `packages/tokens` e no `docs/DESIGN.md`.
- O Metro (bundler do app) precisa enxergar a raiz do repositório; atualizar React exige atualizar o web e o app juntos.
