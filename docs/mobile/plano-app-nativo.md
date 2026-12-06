# Plano: app nativo (React Native)

- Status: **Em andamento**. Conta do Apple Developer Program aprovada; ADRs 0033 a 0036 e 0040 aceitos; estrutura (PR 1) e Apple Wallet (PRs 2 e 3) entregues. Do PR 4 já saíram a sessão por Bearer, o código por e-mail e o esqueleto do app; a Fase 1 tem a entrada por código, Apple e Google, e a Fase 2 tem a carteirinha com saudação, os jogos com RSVP, as votações, benefícios, fotos, documentos, o perfil com exclusão de conta, a Apple Wallet e a barra de baixo. O PR 4 está completo (`app-config` e AASA entregues, e o app já usa os dois: tela "hora de atualizar" abaixo da versão mínima e login pelo link universal); falta o resto da área do sócio.
- Data: 2026-12-04 (atualizado em 2026-12-05)
- Alvo inicial: **iOS**; Android depois, com o mesmo código.

| ADR | Assunto |
|---|---|
| [0033](../adr/0033-app-nativo-da-area-do-socio.md) | App nativo para a área do sócio (muda a regra "só PWA" do DESIGN.md) |
| [0034](../adr/0034-estrutura-do-app-e-pacotes-compartilhados.md) | Estrutura: `apps/mobile` + pacotes compartilhados, e regras para web e app andarem em paralelo (**aceito**) |
| [0035](../adr/0035-sessao-no-app-nativo.md) | Sessão no app: token no Keychain, universal links |
| [0036](../adr/0036-sem-compra-dentro-do-app.md) | Sem compra dentro do app na primeira versão |
| [0040](../adr/0040-entrada-e-contas-no-app.md) | Entrar com Apple, Google ou e-mail (com código); conta nova no app só por Apple ou Google |

---

## 1. Decisões

| # | Decisão | Situação |
|---|---|---|
| D1 | App nativo contraria a regra "site primeiro, como PWA" do DESIGN.md | ADR 0033 aceito; `docs/DESIGN.md` atualizado |
| D2 | Escopo: só área do sócio + conta; admin fica no web; landing no máximo como tela fina | ADR 0033 |
| D3 | Pagamento: v1 sem compra e sem link "seja sócio" (diretriz 3.1.1 da Apple) | ADR 0036 |
| D4 | Auth: token opaco no Keychain, `Authorization: Bearer`, mesmas sessões do servidor; Apple e Google nativos | ADRs 0035 e 0040 |
| D5 | Link mágico abre o app por Universal Links; **código de 6 dígitos no e-mail** como alternativa | ADRs 0035 e 0040 |
| D6 | Cadastro no app: só por Apple ou Google; por e-mail continua no site (Turnstile). App Attest só se o cadastro por e-mail for para o app | ADR 0040 |
| D7 | Compatibilidade da API: só mudanças aditivas; `app-config` com versão mínima | ADR 0034. Os prefixos `/api/socio`/`/api/conta` e o papel `socio` já saíram (PR #23), então o app nasce só com os nomes novos |
| D8 | Conta da Apple | **Aprovada.** Team ID `7R26LNGG2A`; Pass Type ID `pass.com.galoirlanda.card` criado; bundle id do app: `com.galoirlanda.app`, App ID **criado** no grupo do *Sign in with Apple* de `com.galoirlanda.web` (ADR 0040), com *Associated Domains*. Titular e validade do certificado no `docs/deploy.md` |
| D9 | Marca: ícone e loja com a logo do Galo Irlanda, não o escudo | ADR 0033 |
| D10 | Idioma: o app também é pt-BR + EN. O site usa Paraglide (ADR 0031), com textos em `apps/web/messages/*.json` | Os catálogos ficam no site por enquanto. No início do app (PR 4), mover os que ele usar para os pacotes, depois de conferir se o Paraglide roda no Metro/Hermes (idioma pela conta/aparelho, sem URL); senão, o app lê os mesmos JSON com outra biblioteca. O `@galo/shared` já recebe o idioma de fora (`setIntlLocale`, `setApiErrorTexts`) e devolve códigos em vez de texto |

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
    src/api.ts         ApiError, unwrap, errorMessage, photoUrl, setApiErrorTexts
    src/api-context.tsx ApiProvider/useApi (client injetado)
    src/queries/       memberKeys, accountKey e hooks do TanStack Query
    src/time.ts, money.ts, phone.ts, locale.ts (+ testes)
    (depois)           rótulos de enums e catálogos de texto que o app usar
  tokens/              NOVO (@galo/tokens): src/tokens.ts → gera tokens.css; o app importa os objetos
biome.json             sobe para a raiz (vale para todos os workspaces)
tsconfig.base.json     NOVO: opções estritas comuns
```

| Fica no web | Fica no app | Vai para os pacotes |
|---|---|---|
| Rotas, SSR/loaders, CSS Modules, admin inteiro, `uploadPhoto`, `useLeaving`, toast do web | Telas, navegação, Keychain, push, Wallet, câmera, toast nativo | client e erros da API, hooks de dados, chaves de query, horário Dublin/Brasília, dinheiro, telefone, tokens; depois rótulos e textos traduzidos |

---

## 3. Ordem dos PRs

Objetivo: tudo que **move arquivo** sai antes, de uma vez. Depois, quem trabalha no web e quem trabalha no app mexem em pastas diferentes e só se encontram em mudanças pequenas e aditivas. Antes de entrar no app, a **Apple Wallet** chega pelo site: serve a todo sócio com iPhone já, sem esperar o app.

```
PR 1  estrutura: packages/shared, packages/tokens, configs na raiz, CI          (ADR 0034)   ✅ feito
PR 2  Apple Wallet: passe estático (.pkpass) + botão no site                    (ADR 0037)   ✅ feito
PR 3  Apple Wallet: atualização automática (web service do PassKit + APNs)      (ADR 0037)   ✅ feito
PR 4  API para o app (Bearer, app-config, código por e-mail, AASA)
      + esqueleto do apps/mobile                                                (ADRs 0033/0035)
...   fases do app
```

### PR 1 — Estrutura (sem mudança de comportamento) ✅

| Commit | O que faz |
|---|---|
| `chore: share workspace config across apps and packages` | `biome.json` e `tsconfig.base.json` na raiz; Biome como dependência da raiz; scripts `check:packages` e `test:packages` |
| `refactor(web): move platform-free logic to packages/shared` | `time`, `money`, `phone` (regras), `ApiError`/`unwrap`/`errorMessage`/`photoUrl`, `memberKeys`/`useMemberProfile`, `accountKey`/`useAccount` vão para `@galo/shared`. O idioma entra de fora (`setIntlLocale`, `setApiErrorTexts`); telefone devolve código (`phoneLengthProblem`) e o site traduz. Hooks usam `useApi()`; o `__root.tsx` envolve o site em `<ApiProvider>`. `lib/time.ts`, `money.ts`, `phone.ts` e `api.ts` viram reexportações: os ~60 arquivos que importam deles não mudam |
| `refactor(web): generate design tokens from packages/tokens` | `packages/tokens/src/tokens.ts` é a fonte; `npm run tokens -w @galo/tokens` gera `packages/tokens/tokens.css` (idêntico ao antigo, fora o cabeçalho); o `styles.css` importa `@galo/tokens/tokens.css`. Testes: arquivo em dia e nenhum azul |
| `ci: check shared packages` | Job "Pacotes · Biome, tipos e testes" no `ci.yml` |
| `docs: ...` | `CLAUDE.md`, `docs/DESIGN.md`, ADR 0034 aceito, este plano |

Ficou para depois: rótulos de enums e catálogos de texto (dependem do Paraglide no app, D10) e o esqueleto do `apps/mobile` (precisa do bundle id e é o começo do app, ADR 0033).

### PR 2 e 3 — Apple Wallet pelo site ([ADR 0037](../adr/0037-apple-wallet-pelo-site.md))

O iPhone adiciona um `.pkpass` baixado do Safari, sem app. Ao lado do Google Wallet (`MemberWallet`, ADRs 0017/0019), com o mesmo QR (`/en/card/{token}`, ADR 0032).

- **PR 2, passe estático** ✅ (`docs/integracoes/apple-wallet.md`). Passe no idioma da pessoa (como o Google), sem `.lproj`: `GET /api/member/card/apple-wallet` monta e assina o `.pkpass` (manifesto assinado com o certificado do Pass Type ID via `System.Security.Cryptography.Pkcs`, e imagens); botão "Adicionar à Apple Wallet" na carteirinha do site; sem configuração, o botão fica "em breve" e o endpoint responde 503, como o Google. Carteirinha reemitida = adicionar de novo.
- **PR 3, atualização automática** ✅: web service do PassKit (registrar/desregistrar aparelho, números de série alterados, passe mais recente, log), tabela `apple_wallet_registrations`, push pelo APNs com o certificado do passe, chamado junto do `MemberWallet.SyncAsync`. A conexão com o APNs fica atrás de uma interface (fronteira de I/O) que o push do app reaproveita depois.
- **No portal da Apple**: Pass Type ID `pass.com.galoirlanda.card` e certificado criados (Team ID `7R26LNGG2A`); o certificado expira e precisa de dono (`docs/deploy.md`).

### PR 4 — API para o app + esqueleto do `apps/mobile`

| Commit | O que faz |
|---|---|
| `feat(api): bearer sessions for native clients` ✅ | ADR 0035: `ConsumeMagicLink` (e `ConfirmSignup`) aceitam `client: "native"` e devolvem `sessionToken`; esquema de auth que escolhe Bearer quando há `Authorization` e cookie nos demais; só o SHA-256 do token no banco; sair e "sair de todos" revogam; sessões listadas em `/account` mostram o aparelho. Testes de integração (caminho feliz, token inválido/revogado, cookie continua igual) |
| `feat(api): sign in with an emailed code` ✅ | Código de 6 dígitos no mesmo e-mail do link (D5): validade curta, poucas tentativas, consumo atômico, rate limit por e-mail e IP |
| `feat(api): sign in with apple and google from the app` ✅ | ADR 0040: `POST` com o `id_token` do aparelho (assinatura, emissor, audiência do app, nonce), reaproveitando o `ExternalSignIn`; devolve `sessionToken`. Testes com o provedor de mentira |
| `feat(api): app config with minimum supported version` ✅ | `GET /api/public/app-config` → `{ minSupportedVersion }` (config `App__MinSupportedVersion`) |
| `feat(web): serve apple app site association` ✅ | `apps/web/public/.well-known/apple-app-site-association` com Team ID + bundle id, cobrindo só `/sign-in` e `/en/sign-in` (o app conclui o login por `/sign-in?token=`; a confirmação de cadastro, `/sign-up/confirm`, continua no site porque conta nova no app é só por Apple/Google). A verificação da carteirinha (`/en/card/*`, ADR 0032) continua no site: quem lê o QR é o pub |
| `feat(mobile): scaffold expo app` ✅ | `apps/mobile` nos `workspaces`; Expo (SDK estável com o mesmo React 19.x do web), Expo Router, fontes, `@galo/tokens`, `metro.config.js` enxergando a raiz; uma tela que chama `GET /api/health` pelo client compartilhado; `app.config.ts` com o bundle id; `eas.json` (development/preview/production); job `mobile-checks` no CI |

Esqueleto entregue: Expo SDK 58 (React 19.3.0, fixado no repositório todo por `overrides`), uma tela com a marca, os relógios de Dublin e Brasília e a checagem de `/health`; job "App · Biome, tipos e bundle" no CI. Como abrir no iPhone: [`rodar-no-iphone.md`](rodar-no-iphone.md).
| `chore: regenerate api client` | `npm run api:types` |

Critério de pronto: o web continua usando cookie sem perceber nada; um `curl` com Bearer acessa `/api/member/me`; o app abre no simulador e mostra a resposta do `/api/health`.

### Depois da fundação: trilhas em paralelo

```
main ──PR1──PR2──PR3──PR4──┬── web: features do site ...
                           ├── app: Fase 1 (login) → Fase 2 (área do sócio) → ...
                           └── api: push e o que as duas trilhas pedirem (aditivo)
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

## 5. Mudanças na API (além dos PRs 1–4)

1. **Aparelhos e push**: `device_tokens` (user_id, plataforma, token, app_version, last_seen_at); `Account/RegisterDevice` / `UnregisterDevice`; `IPushSender` (fronteira de I/O, sobre a mesma conexão APNs da Apple Wallet); disparos pelo tick do `/internal` ("Embarcando em 1h", votação nova, lembrete de RSVP). Opt-in por categoria; conteúdo nunca no audit_log. ADR próprio.
2. **Exclusão de conta** acessível no app (Apple 5.1.1(v)) — já existe (ADR 0028).

---

## 6. Fases do app (depois da fundação)

**Fase 1 — login**: componentes base (botão pílula ✅, `FlapTile`, `StatusPill`, card); Apple e Google nativos ✅; e-mail → código ✅ ou link mágico (universal link) → Keychain ✅ → `useMe()` ✅; sair ✅; TestFlight interno.

**Fase 2 — paridade da área do sócio (MVP)**: saudação ✅, carteirinha em cartão de embarque com QR (**cache offline**) ✅, próximo embarque com RSVP (Vou / Talvez / Não vou) ✅, horário sempre Dublin + Brasília ✅; meus embarques ✅, votações ✅, benefícios ✅, fotos em que apareço ✅, documentos ✅, perfil ✅ (nome, telefone, cidade, novidades, marcação em fotos), exclusão de conta ✅ (falta revogar o Sign in with Apple, ADR 0040), "Adicionar à Wallet" ✅ (Apple, pelo `.pkpass` do site); estado "ainda não é sócio" sem botão de compra ✅; barra inferior Carteirinha · Jogos · Votações · Perfil ✅ (benefícios, fotos e documentos abrem a partir do Perfil); Dynamic Type, VoiceOver, alvos ≥ 44 pt.

**Fase 3 — o que só o nativo dá**: push (permissão pedida em momento oportuno), "Adicionar à Apple Wallet" direto no app (PassKit, com o mesmo `.pkpass` dos PRs 2–3), "Pôr na agenda" com `expo-calendar`, widget do próximo jogo (opcional).

**Fase 4 — App Store**: rótulos de privacidade + privacy manifest; notas de revisão com conta de sócio de demonstração; TestFlight externo com sócios; política de versões (runtime version ligada a mudanças nativas). **Antes da revisão**: revogar o *Sign in with Apple* na Apple quando a conta for excluída (ADR 0040).

**Fase 5 — Android**: App Links (`assetlinks.json`), FCM, Play Integrity (se D6); regras de cobrança do Google Play parecidas — D3 vale igual.

---

## 7. Riscos

- **Revisão da Apple sobre pagamento** (D3/ADR 0036).
- **Link mágico no celular** (navegador ou aparelho errado) — código por e-mail cedo.
- **Duas UIs para manter** — incluir "vai pro app também?" no planejamento de cada feature.
- **Contrato da API** — versões antigas do app vivem meses.
- **Projeto de voluntários** — conta da Apple, certificados (APNs, assinatura do Wallet) e renovações precisam de dono e de lugar no `docs/deploy.md`.
