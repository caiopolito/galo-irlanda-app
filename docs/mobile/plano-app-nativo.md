# Plano: app nativo (React Native)

- Status: **Planejamento**. Conta do Apple Developer Program aprovada; decisões em ADR (0033–0036, propostos).
- Data: 2026-12-04
- Alvo inicial: **iOS**; Android depois, com o mesmo código.

| ADR | Assunto |
|---|---|
| [0033](../adr/0033-app-nativo-da-area-do-socio.md) | App nativo para a área do sócio (muda a regra "só PWA" do DESIGN.md) |
| [0034](../adr/0034-estrutura-do-app-e-pacotes-compartilhados.md) | Estrutura: `apps/mobile` + pacotes compartilhados, e regras para web e app andarem em paralelo |
| [0035](../adr/0035-sessao-no-app-nativo.md) | Sessão no app: token no Keychain, universal links |
| [0036](../adr/0036-sem-compra-dentro-do-app.md) | Sem compra dentro do app na primeira versão |

---

## 1. Decisões

| # | Decisão | Situação |
|---|---|---|
| D1 | App nativo contraria a regra "site primeiro, como PWA" do DESIGN.md | ADR 0033 (proposto). Ao aceitar, atualizar o DESIGN.md |
| D2 | Escopo: só área do sócio + conta; admin fica no web; landing no máximo como tela fina | ADR 0033 |
| D3 | Pagamento: v1 sem compra e sem link "seja sócio" (diretriz 3.1.1 da Apple) | ADR 0036 |
| D4 | Auth: token opaco no Keychain, `Authorization: Bearer`, mesmas sessões do servidor | ADR 0035 |
| D5 | Link mágico abre o app por Universal Links; código por e-mail como alternativa | ADR 0035 (código: a decidir) |
| D6 | Cadastro: v1 pelo site (Turnstile é só web); App Attest depois | Em aberto |
| D7 | Compatibilidade da API: só mudanças aditivas; `app-config` com versão mínima | ADR 0034. Os prefixos `/api/socio`/`/api/conta` e o papel `socio` já saíram (PR #23), então o app nasce só com os nomes novos |
| D8 | Conta da Apple | **Aprovada.** Falta registrar no `docs/deploy.md` quem é o titular, o Team ID e o bundle id (`com.galoirlanda.app`) |
| D9 | Marca: ícone e loja com a logo do Galo Irlanda, não o escudo | ADR 0033 |
| D10 | Idioma: o app também é pt-BR + EN. O site usa Paraglide (ADR 0031), com textos em `apps/web/messages/*.json` | Mover os catálogos para `packages/shared` e compilar o Paraglide também no app (estratégia de idioma sem URL: preferência da conta/aparelho). **Validar no PR 1**; se o Paraglide não rodar bem no Metro/Hermes, o app lê os mesmos JSON com outra biblioteca |

---

## 2. Estrutura: como projetos abertos separam web e nativo

| Padrão | Exemplos | Quando faz sentido |
|---|---|---|
| Repositórios separados, só a API em comum | Mattermost (`mattermost-mobile`), Rocket.Chat (`Rocket.Chat.ReactNative`), Signal, Element | Times diferentes por plataforma; apps 100% nativos |
| **Monorepo, UIs separadas + pacotes compartilhados** | Immich (`web/` SvelteKit, `mobile/` Flutter, clients gerados do OpenAPI), template create-t3-turbo (`apps/nextjs`, `apps/expo`, `packages/*`) | Web já existe com SSR/SEO e um time pequeno adiciona o app |
| Um código universal (react-native-web) | Bluesky (`social-app`), Expensify (`App`); variações por arquivo `.web.tsx` / `.native.tsx` / `.ios.tsx` | Produto nascido app; web é "o app no navegador" |
| Casca nativa do site (Capacitor/WebView) | Vários apps de notas/produtividade | Time mínimo, velocidade acima da sensação nativa |

**Escolha: monorepo com UIs separadas** (o mais parecido com o Immich): o site tem SSR na Cloudflare, um admin que só faz sentido no web e um client gerado do OpenAPI; o time é pequeno. Dentro do `apps/mobile`, os arquivos `.ios.tsx`/`.android.tsx` cuidam das diferenças quando o Android chegar.

### Por que o front atual não vira app sozinho
O web desenha HTML com CSS Modules e roteia com TanStack Start (SSR na Cloudflare); o React Native desenha componentes nativos (`<View>`, `<Text>`) com `StyleSheet` e roteia com Expo Router. **A camada visual não se reaproveita**; dados, tipos, regras e textos, sim (~70–80% da lógica).

### Estrutura alvo

```
apps/
  web/                 TanStack Start (sem mudança de stack)
  mobile/              NOVO: Expo + Expo Router
    app/               rotas por arquivo: (auth)/sign-in, (member)/index, card, matches, polls, profile
    src/components/    UI nativa (Button, FlapTile, StatusPill, BoardingPass...)
    src/lib/           api (Bearer + Keychain), push, wallet, storage
    app.config.ts, eas.json, metro.config.js
  api/                 .NET (sem mudança de estrutura)
packages/
  api-client/          já existe; funciona no RN como está
  shared/              NOVO (@galo/shared): tudo que não desenha nada
    src/api/           ApiError, unwrap, errorMessage, ApiProvider/useApi (client injetado)
    src/queries/       memberKeys, accountKeys e hooks do TanStack Query
    src/lib/           time (ADR 0009), money, phone (+ testes)
    src/labels/        rótulos de enums
    messages/          catálogos pt-BR/en do Paraglide (saem de apps/web/messages)
  tokens/              NOVO (@galo/tokens): tokens.ts → gera tokens.css do web; o app importa o objeto
biome.json             sobe para a raiz (vale para todos os workspaces)
tsconfig.base.json     NOVO: opções estritas comuns
```

| Fica no web | Fica no app | Vai para os pacotes |
|---|---|---|
| Rotas, SSR/loaders, CSS Modules, admin inteiro, `uploadPhoto`, `useLeaving`, toast do web | Telas, navegação, Keychain, push, Wallet, câmera, toast nativo | client e erros da API, hooks de dados, chaves de query, horário Dublin/Brasília, dinheiro, telefone, rótulos, tokens, textos traduzidos (Paraglide) |

---

## 3. Fundação primeiro: dois PRs antes de qualquer feature

Objetivo: tudo que **move arquivo** ou **muda contrato** sai antes, de uma vez. Depois disso, quem trabalha no web e quem trabalha no app mexem em pastas diferentes e só se encontram em mudanças pequenas e aditivas.

### PR 1 — Estrutura (sem mudança de comportamento)

| Commit | O que faz |
|---|---|
| `chore: share workspace config across apps and packages` | `biome.json` da raiz (sai de `apps/web`), `tsconfig.base.json`, `apps/mobile` nos `workspaces`, scripts `check:shared`, `test:shared`, `check:mobile` |
| `refactor(web): move platform-free logic to packages/shared` | Move `lib/time.ts`, `money.ts`, `phone.ts` (+ testes, `libphonenumber-js`), `ApiError`/`unwrap`/`errorMessage`, `features/member/useMember.ts`, `features/account/useAccount.ts`, rótulos de `features/admin/ui/labels.ts` que o sócio vê, catálogos `messages/*.json` (o web continua compilando o Paraglide a partir deles). Hooks passam a usar `useApi()` (client injetado por `ApiProvider`). `lib/api.ts` do web continua existindo, cria o client com cookie e reexporta o que mudou de lugar — o admin não precisa mudar imports |
| `refactor(web): generate design tokens from packages/tokens` | `packages/tokens/src/tokens.ts` vira a fonte; um script gera `apps/web/src/styles/tokens.css` (commitado, com aviso "gerado"); teste falha se estiver fora de sincronia. Mesmos valores de hoje |
| `feat(mobile): scaffold expo app` | Expo (SDK estável mais recente com React 19.x, igual ao web), Expo Router, fontes (Young Serif, Figtree, Reenie Beanie), tokens, `metro.config.js` enxergando a raiz, uma tela que chama `GET /api/health` pelo client compartilhado. `app.config.ts` com `com.galoirlanda.app`; `eas.json` com perfis development/preview/production |
| `ci: check shared packages and mobile app` | `ci.yml` ganha `shared-checks` (Biome, tsc, Vitest) e `mobile-checks` (Biome, tsc, Jest). Build de iOS fica no EAS, não no GitHub |
| `docs: ...` | `CLAUDE.md` (estrutura, comandos, "lógica sem DOM vai para `packages/shared`"), `docs/DESIGN.md` (tokens agora em `packages/tokens`), ADRs 0033–0036 aceitos |

Critério de pronto: `check:web`, `test:web`, `build:web`, `test:api` verdes e o site idêntico; o app abre no simulador e mostra a resposta do `/api/health`.

### PR 2 — API pronta para o app (contrato só aditivo)

| Commit | O que faz |
|---|---|
| `feat(api): bearer sessions for native clients` | ADR 0035: `ConsumeMagicLink` (e `ConfirmSignup`) aceitam `client: "native"` e devolvem `sessionToken`; esquema de auth que escolhe Bearer quando há `Authorization` e cookie nos demais; só o SHA-256 do token no banco; sair e "sair de todos" revogam; sessões listadas em `/account` mostram o aparelho. Testes de integração (caminho feliz, token inválido/revogado, cookie continua igual) |
| `feat(api): app config with minimum supported version` | `GET /api/public/app-config` → `{ minSupportedVersion }` (config `App__MinSupportedVersion`) |
| `feat(web): serve apple app site association` | `apps/web/public/.well-known/apple-app-site-association` com Team ID + bundle id, cobrindo `/sign-in`, `/sign-up/confirm` e as versões com `/en`. A verificação da carteirinha (`/en/card/*`, ADR 0032) continua no site: quem lê o QR é o pub |
| `chore: regenerate api client` | `npm run api:types` |

Critério de pronto: o web continua usando cookie sem perceber nada; um `curl` com Bearer acessa `/api/member/me`.

### Depois da fundação: trilhas em paralelo

```
main ──PR1──PR2──┬── web: entregas restantes do ADR 0031, features do site ...
                 ├── app: Fase 1 (login) → Fase 2 (área do sócio) → ...
                 └── api: Apple Wallet, push (aditivos; servem às duas trilhas)
```

Regras para uma trilha não travar a outra (ADR 0034):
- **Dono por pasta**: `apps/web` é da trilha web, `apps/mobile` da trilha app. `packages/*` muda em PRs **pequenos e rápidos**, com os dois apps compilando no CI.
- **API primeiro e aditiva**: feature nova entra na API (campo/endpoint novo, nada removido); web e app consomem cada um no seu ritmo. Remoção só em expandir → contrair (ADR 0015), esperando a versão mínima do app.
- **Arquivos gerados nunca se resolvem na mão**: `packages/api-client/src/schema.d.ts`, `routeTree.gen.ts`, `package-lock.json` e o snapshot de migrations do EF — em conflito, aceitar o da `main` e gerar de novo (`npm run api:types`, `npm install`, recriar a migration).
- **Feature que mexe nos dois lados**: um PR por lado (`feat(api)` → `feat(web)` / `feat(mobile)`), como no padrão de commits.

---

## 4. Stack do app

| Área | Escolha | Motivo |
|---|---|---|
| Framework | **Expo + React Native** (New Architecture) | Build/assinatura/envio pela nuvem (EAS), sem projeto Xcode manual; módulos nativos via config plugins |
| Navegação | **Expo Router** | Rotas por arquivo, como o TanStack Router; universal links nativos |
| Dados | TanStack Query + `@galo/api-client` + `@galo/shared` | Mesmos hooks e tipos do web |
| Estilo | `StyleSheet` + `@galo/tokens` | Mantém "nada de hex solto" |
| Fontes | `expo-font` | Mesma identidade |
| Segredo | `expo-secure-store` (Keychain) | Token de sessão |
| Push | `expo-notifications` + APNs | Fase 3 |
| QR | `react-native-qrcode-svg` | Carteirinha offline |
| Testes | Jest (jest-expo) no app; Vitest nos pacotes; **Maestro** para E2E | |
| Entrega | EAS Build → EAS Submit (TestFlight/App Store); EAS Update para correções de JS | macOS no GitHub é caro |

`Intl` com `timeZone` funciona no Hermes; os testes de horário de verão de `time.test.ts` também rodam no app (Jest usa o mesmo código).

---

## 5. Mudanças na API (além da fundação)

1. **Aparelhos e push**: `device_tokens` (user_id, plataforma, token, app_version, last_seen_at); `Account/RegisterDevice` / `UnregisterDevice`; `IPushSender` (fronteira de I/O); disparos pelo tick do `/internal` ("Embarcando em 1h", votação nova, lembrete de RSVP). Opt-in por categoria; conteúdo nunca no audit_log. ADR próprio.
2. **Apple Wallet** (pendente no DESIGN.md): `GET /api/member/card/apple-wallet` com `.pkpass` assinado e o mesmo QR; depois o web service do PassKit (espelho do `MemberWallet.SyncAsync`). Serve ao site também.
3. **Exclusão de conta** acessível no app (Apple 5.1.1(v)) — já existe (ADR 0028).

---

## 6. Fases do app (depois da fundação)

**Fase 1 — login**: componentes base (botão pílula, `FlapTile`, `StatusPill`, card); e-mail → link mágico → universal link → Keychain → `useMe()`; TestFlight interno.

**Fase 2 — paridade da área do sócio (MVP)**: saudação, carteirinha em cartão de embarque com QR (**cache offline**), próximo embarque com RSVP (Vou / Talvez / Não vou), horário sempre Dublin + Brasília; meus embarques, votações, benefícios, fotos em que apareço, documentos, perfil, exclusão de conta, "Adicionar à Wallet"; estado "ainda não é sócio" sem botão de compra; barra inferior Carteirinha · Jogos · Votações · Perfil; Dynamic Type, VoiceOver, alvos ≥ 44 pt.

**Fase 3 — o que só o nativo dá**: push (permissão pedida em momento oportuno), Apple Wallet, "Pôr na agenda" com `expo-calendar`, widget do próximo jogo (opcional).

**Fase 4 — App Store**: rótulos de privacidade + privacy manifest; notas de revisão com conta de sócio de demonstração; TestFlight externo com sócios; política de versões (runtime version ligada a mudanças nativas).

**Fase 5 — Android**: App Links (`assetlinks.json`), FCM, Play Integrity (se D6); regras de cobrança do Google Play parecidas — D3 vale igual.

---

## 7. Riscos

- **Revisão da Apple sobre pagamento** (D3/ADR 0036).
- **Link mágico no celular** (navegador ou aparelho errado) — código por e-mail cedo.
- **Duas UIs para manter** — incluir "vai pro app também?" no planejamento de cada feature.
- **Contrato da API** — versões antigas do app vivem meses.
- **Projeto de voluntários** — conta da Apple, certificados (APNs, assinatura do Wallet) e renovações precisam de dono e de lugar no `docs/deploy.md`.
