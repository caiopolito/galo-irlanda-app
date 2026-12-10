# CLAUDE.md — Galo Irlanda

Site da torcida de atleticanos na Irlanda: landing pública, área do sócio (`/member`) e painel admin (`/admin`).
Código e comentários em **português**; textos de interface em português (tom mineiro, bem-humorado) **e inglês** (ADR 0031). Commits em inglês.

Antes de mexer em algo grande, leia a fonte da verdade:
- `docs/DESIGN.md` — identidade visual, estrutura das páginas e **regras do produto** (obrigatórias).
- `docs/api/ARQUITETURA.md` — como a API é organizada e as regras do time.
- `docs/database/schema.md` — modelo de dados. `docs/adr/` — decisões (ADR 0001–0044). App nativo: `docs/mobile/plano-app-nativo.md`.
- `docs/layout/*.dc.html` — telas de referência (HTML do canvas de design; estilos inline podem ser portados).

## Estrutura

```
apps/web             TanStack Start (React 19 + Vite 8) — SSR na Cloudflare Workers
apps/mobile          app nativo (Expo + Expo Router, iOS primeiro; ADRs 0033–0036, 0040). `npm run dev:mobile`; `docs/mobile/rodar-no-iphone.md`
apps/cron            Worker da Cloudflare que chama o tick da API de hora em hora (ADR 0038)
apps/api             .NET 10, Minimal APIs, Vertical Slice — Fly.io, Postgres (Neon) via EF Core
packages/api-client  client TypeScript (openapi-fetch) gerado do OpenAPI da API
packages/shared      @galo/shared: código sem DOM comum ao site e ao futuro app (ADR 0034) — erros da API, hooks de dados, horário, dinheiro, telefone
packages/tokens      @galo/tokens: tokens de design (src/tokens.ts) → gera tokens.css do site
biome.json, tsconfig.base.json  configuração comum a todos os workspaces
docs/                design, ADRs, arquitetura, schema, layouts
compose.yaml         Postgres 17 local (galo/galo/galo, porta 5432)
.github/workflows/   ci.yml (testes e checagens: PR para a main e reaproveitado pelo deploy), deploy.yml (push na main: ci → Fly → Cloudflare), cron.yml (tick à mão; o agendado é o Worker de `apps/cron`), fixtures.yml (sync diário dos jogos) e backup.yml (cópia diária do banco, `docs/backup.md`)
apps/api/Dockerfile, fly.toml, .env.production (gitignorado) — produção: ver docs/deploy.md
```

`src/` e `build/` na raiz são sobras vazias do app CRA antigo (removido pelo ADR 0013) — não usar nem recriar.

## Comandos (rodar da raiz)

```bash
npm install
npm run db:up          # Postgres local
npm run db:migrate     # aplica migrations
npm run dev:api        # API em http://localhost:5137 (OpenAPI em /openapi/v1.json, só em Development)
npm run dev:api:app    # API para o app no iPhone: ouve na rede e só escreve os e-mails no log
npm run dev:web        # front em http://localhost:3000 (Vite faz proxy de /api → 5137)
npm run db:seed-layout # conteúdo inicial do layout (só roda se o banco estiver vazio)
npm run api:types      # regenera packages/api-client/src/schema.d.ts (API precisa estar rodando)
npm run check:web      # Biome + tsc
npm run test:web       # Vitest (src/**/*.test.ts)
npm run check:packages # Biome + tsc de packages/shared e packages/tokens
npm run test:packages  # Vitest dos pacotes
npm run tokens -w @galo/tokens  # regenera packages/tokens/tokens.css depois de mudar src/tokens.ts
npm run test:api       # xUnit v3 + Testcontainers (precisa de Docker)
npm run build:web
npm run dev:mobile     # app no Expo (rodar no PowerShell ou no Mac, não no WSL)
npm run check:mobile   # Biome + tsc do app
```

Nova migration:
```bash
cd apps/api && dotnet ef migrations add NomeDescritivo --project src/GaloIrlanda.Api --output-dir Data/Migrations
```

Login local: e-mail não é enviado em dev, o link mágico aparece no log da API. Primeiro admin: `Admin__BootstrapEmail=voce@exemplo.com npm run dev:api`.

## Checklist de verificação antes de concluir

- Mudou a API → `npm run test:api` e, se o contrato mudou, `npm run api:types` e `npm run check:web`.
- Mudou o front → `npm run check:web` e `npm run test:web`. Mudou `packages/shared` ou `packages/tokens` → também `npm run check:packages` e `npm run test:packages`.
- Mudou entidade/configuração EF → criar migration (uma por PR, nome descritivo) e conferir o SQL gerado.
- Mudou comportamento, regra ou decisão → atualizar o doc correspondente em `docs/` (DESIGN, ARQUITETURA, schema, README). Decisão de arquitetura nova → **novo ADR** (não reescrever ADR antigo) e atualizar `docs/adr/README.md`.

---

## API (`apps/api/src/GaloIrlanda.Api`)

```
Common/        Auth (Roles, Policies, CurrentUser), Http (grupos de rota, CSRF, /internal, erros, CORS),
               Localization (Languages, Texts + .resx),
               Validation (ValidationFilter), Observability (erros no Sentry), Paging, Text (Slug), OpenApi
Data/          AppDbContext, AuditingInterceptor, EnumText, DataSetup, Migrations/
Domain/        entidades + IEntityTypeConfiguration no mesmo arquivo
Integrations/  Email (Resend), Storage (R2 / Local), Stripe, AppStore (confere as compras do app), AwsLocation, GoogleWallet, AppleWallet (assinatura do .pkpass), Turnstile, Cloudflare (deploy hook), Espn (só interpreta; o workflow busca)
Features/      uma pasta por recurso, um arquivo por caso de uso
```

Features existentes: Auth, Events, Posts, Photos, Cities, Venues, Milestones, Settings, Users, History, Publishing,
Landing, Fixtures, Membership (planos, Stripe Checkout + webhook), Kits (entrega), Account (perfil, exclusão, novidades), MemberArea, Members, Polls, Benefits, Documents, Shop (loja, ADR 0043; `docs/loja/plano-loja.md`), Health, Seed.

### Anatomia de um slice (seguir sempre)

```csharp
public static class CreateThing            // verbo + substantivo; nada de "ThingService"
{
    public sealed record Request(...);
    public sealed record Response(...);
    public sealed class Validator : AbstractValidator<Request> { ... }   // mensagem própria: ver regra 4

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", Handle)
            .WithName(nameof(CreateThing))   // obrigatório: vira o nome da operação no client TS
            .WithSummary("...")
            .WithValidation<Request>();

    private static async Task<Results<Created<Response>, ValidationProblem>> Handle(
        Request request, AppDbContext db, TimeProvider clock, CancellationToken ct) { ... }
}
```

- Registrar o slice no `XxxModule.cs` da pasta (`MapXxxEndpoints(this EndpointGroups groups)`), e um módulo novo em `Program.cs` (`groups.MapXxxEndpoints()`; serviços em `services.AddXxx()`).
- Admin e público do mesmo recurso ficam na **mesma pasta**; quem decide o acesso é o grupo:

| Grupo (`EndpointGroups`) | Prefixo | Acesso |
|---|---|---|
| `Admin` | `/api/admin/{recurso}` | policy `editor` (editor/admin); exclusões e usuários: `.RequireAuthorization(Policies.Admin)`. Toda mutação dispara `TriggerSiteRebuildFilter` |
| `Public` | `/api/public/{recurso}` | anônimo |
| `Member` | `/api/member/...` | policy `member` |
| `Account` | `/api/account/...` | qualquer usuário logado (ADR 0026) |
| `Auth` | `/api/auth/*` | anônimo, rate limit |
| (fora de `/api`) | `/auth/{provedor}/start` e `/callback` | anônimo: ida e volta do Google/Apple |
| `Internal` | `/internal/*` | header `X-Internal-Secret`, fora do OpenAPI |

Tags de OpenAPI no padrão `"Admin · Eventos"`, `"Público"`, `"Sócio"`. Toda mutação em `/api` exige o header `X-Galo-Csrf: 1`.

### Regras

1. **Leitura**: projeção (`Select`) direto para o DTO do próprio slice. Nunca devolver entidade nem reaproveitar DTO de outro slice.
2. **Escrita**: carregar entidade → alterar → `SaveChangesAsync`. Datas, autor, `audit_log` e pedido de regeração do site são automáticos via `AuditingInterceptor`. `ExecuteUpdate`/`ExecuteDelete` só em manutenção (pulam o interceptor).
3. **Concorrência otimista**: entidades editáveis têm `uint Version` (xmin, `IsRowVersion()`); o Request de update recebe `Version` e faz `db.Entry(e).Property(x => x.Version).OriginalValue = request.Version`. Conflito → 409 pelo `DbExceptionHandler`. Respostas de escrita devolvem a nova `Version`.
4. **Erros**: regra de negócio → `TypedResults.ValidationProblem` com chave do campo em camelCase (o front lê `error.field("nome")`). Unicidade/versão → 409 global. Texto que a pessoa lê (admin incluído) sai de `Texts` (nos dois `.resx`; `.WithMessage(_ => Texts.X)`). Campo validado novo ganha o rótulo da tela em `Field.Nome` nos dois `.resx` (um teste cobra); e-mail ou passe escrito para alguém usa `Languages.Use(user.Locale)` (ADR 0031).
5. **Tempo**: `DateTimeOffset` em UTC, sempre via `TimeProvider` injetado (nunca `DateTime.UtcNow`/`DateTimeOffset.UtcNow`). Converter entrada com `.ToUniversalTime()`.
6. **Duplicar antes de abstrair**: 3ª repetição → extrair (pasta da feature se só ela usa; `Common/` se várias).
7. **Interface só em fronteira de I/O** que teste troca (`IEmailSender`, `IDeployHook`, `IObjectStorage`, `IStripeGateway`, `IGoogleWalletApi`, `IApplePushSender`, `ITurnstileVerifier`, `IProviderKeys`, `IAppleTokens`, `IAddressLookup`).
8. Compila com `TreatWarningsAsErrors` e `Nullable` — não deixar warnings.
9. Versões de pacotes só em `Directory.Packages.props`. **Não usar**: MediatR, AutoMapper, FluentAssertions 8+, ImageSharp, Swashbuckle, Carter/FastEndpoints, Hangfire/Quartz, repositório genérico, Specification, ErrorOr/OneOf.

### Modelo de dados (ADR 0015)

- Entidade em `Domain/` com a configuração EF no mesmo arquivo; conteúdo do admin herda `AuditableEntity` e chama `b.ConfigureAudit()`. Conteúdo que aparece no site implementa `IPublicContent` (mudança gera pedido de regeração).
- Chaves UUID v7 (`Guid.CreateVersion7()`); exceções: `cities.code` (`char(3)`, ex. `DUB`), `bigint identity` em tabelas só de inserção.
- Nomes snake_case automáticos, tabelas no plural; índices/checks com prefixos `ix_`, `ux_`, `ck_`, `fk_`.
- Enums como `text` + CHECK: `.HasTextConversion()` + `HasCheckConstraint(..., EnumText<T>.CheckSql("coluna"))`. JSON da API usa enums em snake_case.
- Novo `DbSet` em `AppDbContext`. Seed de dado editável por SQL na migration com `ON CONFLICT DO NOTHING` (nunca `HasData`).
- Exclusão: conteúdo é apagado de vez (histórico fica no audit_log); post retirado vira `archived`; fotos usam `deleted_at`; usuários nunca são apagados, só anonimizados (`status = 'erased'`).
- Nunca gravar no audit_log e-mail, token, user agent, votos ou RSVP.

### Testes (`apps/api/tests/GaloIrlanda.Api.Tests`)

- Espelham `Features/`. **Todo slice novo tem teste de integração**: caminho feliz, autorização (anônimo/papel errado) e validação.
- Um Postgres via Testcontainers para a suíte toda (`[assembly: AssemblyFixture(typeof(ApiFactory))]`), testes em série.
- Padrão de classe: `public sealed class XxxTests(ApiFactory api) : IAsyncLifetime`, com `await api.ResetAsync()` no `InitializeAsync`.
- Helpers do `ApiFactory`: `CreateClientAsAsync(Roles.Editor | Roles.Admin | null)`, `CreateClientWithUserAsync`, `CreateMemberClientAsync(active)`, `CreateBrowserClient()` (cookies reais), `SeedAsync(entity)`, `CreateDbContext()`, `Clock` (`FakeTimeProvider`, começa em 2026-11-01 12:00 UTC), fakes `DeployHook`, `Email`, `Storage`, `Stripe`, `Turnstile`, `ApplePush` (registra os avisos ao APNs), `GoogleWallet` (registra os `PATCH` de passe; `Fail = true` simula o Google fora do ar). O Google Wallet já vem configurado com uma chave RSA de teste (`ApiFactory.GoogleWalletKey`).
- Serializar com `Json.Options`; usar `TestContext.Current.CancellationToken`. Nomes de teste em inglês com underscores.

### Integrações e config

Config por `appsettings*.json` / variáveis (`Seção__Chave`): `ConnectionStrings__Db`, `Site__PublicUrl`, `Site__Origins__0`, `Email__*`, `Storage__*` (em dev `Provider=Local`, arquivos em `.data/media` servidos em `/media/`), `Stripe__SecretKey|WebhookSecret` e `Stripe__Prices__Monthly|Yearly|KitMonthly|KitYearly` (sem chave, webhook e mensal o checkout responde 503; `docs/integracoes/stripe.md`), `Cloudflare__DeployHookUrl`, `AppStore__BundleId|MonthlyProductId|YearlyProductId|AllowSandbox` (assinatura pelo app, nada secreto; `docs/integracoes/app-store-assinaturas.md`), `AwsLocation__ApiKey|Region` (Eircode → endereço na loja; sem chave a pessoa digita; `docs/integracoes/aws-location.md`), `Turnstile__SecretKey` (sem ela, em produção cadastro e adesão respondem 503; a chave pública é o segredo `TURNSTILE_SITE_KEY` do GitHub, lido no build do site), `Internal__Secret`, `Sentry__Dsn` (erros da API, sem dados pessoais; vazio desliga; `docs/monitoring.md`), `Admin__BootstrapEmail`, `Internal__Secret` (usado também pelo workflow de jogos; a ESPN não usa chave), `GoogleWallet__IssuerId|ServiceAccountEmail|PrivateKey|LogoUrl` (sem eles o botão do Wallet fica "em breve" e o endpoint responde 503), `AppleWallet__Certificate|CertificatePassword` (`.p12` em base64 e senha; `PassTypeId` e `TeamId` já no `appsettings.json`; sem certificado, o botão do Apple Wallet fica "em breve" e o endpoint responde 503). Nunca commitar segredos: **local** → `dotnet user-secrets set "Stripe:SecretKey" "..." --project apps/api/src/GaloIrlanda.Api` (só em Development; `UserSecretsId` já está no csproj); **produção** → `apps/api/.env.production` (gitignorado) importado com `fly secrets set` (só linhas `NOME=valor` preenchidas, como argumentos; ver `docs/deploy.md`). Config não secreta de produção fica no `apps/api/fly.toml` (`[env]`). Nunca colocar segredo em `appsettings*.json`.

- **Auth**: link mágico + cookie de sessão com tabelas próprias (sem ASP.NET Identity — ADR 0014). Papéis: `admin`, `editor`, `member`. O app nativo usa a mesma sessão por `Authorization: Bearer` (ADR 0035): `consume` e `signup/confirm` com `client: "native"` devolvem o token em vez do cookie (`NativeSession`); pedido de link com `client: "native"` manda também um código de 6 dígitos, trocado em `POST /api/auth/magic-link/code` (5 tentativas, só o mais recente).
- **Google e Apple no app** (ADR 0040): `POST /api/auth/native/{provedor}` valida o `id_token` do aparelho (`NativeIdTokens`; chaves por `IProviderKeys`, fronteira de I/O) e devolve o token da sessão.
- **Google e Apple** (ADR 0039, `docs/integracoes/login-social.md`): `ExternalProviders` registra só o que está configurado (`Auth__Google__ClientId|ClientSecret`, `Auth__Apple__KeyId|PrivateKey`, `Auth__PublicApiUrl`). Conta criada assim não tem telefone (`PhoneReminder` no site).
- **Dados da pessoa** (GDPR): `GET /api/account/export` (`ExportMyData`) baixa tudo que guardamos sobre quem está logado, sem segredos; dado pessoal novo entra lá e na exclusão (`DeleteAccount`).
- **E-mail**: link de acesso e confirmação de cadastro têm limite por endereço (`EmailAllowance`: 1/min, 3/15 min, 6/dia), que não vale quando o envio só escreve no log (`IEmailSender.SpendsQuota`). Envio que pode falhar usa `email.TrySendAsync` (vira `LogError`, sem o endereço); a resposta não pode revelar se a conta existe.
- **Sócio**: "pagou, virou sócio" — `/join` (tarifa) → `/join/details` → Stripe Checkout → webhook `POST /stripe/webhook` cria o sócio (Stripe é a fonte da verdade da mensalidade). No app do iPhone a assinatura é da Apple, só sem kit (ADR 0044): `subscriptions.store`, `POST /api/account/membership/apple` e os avisos em `POST /app-store/notifications`. Quem checa se está em dia usa `Subscription.ActiveStatuses`, que vale para as duas.
- **Planos e kit** (ADR 0025): quatro tarifas (`MembershipPlan`); os valores são lidos do Stripe por `PlanCatalog`, nunca fixos no código. A assinatura guarda `BillingInterval`; o kit pago vira `kit_orders` (independente da assinatura), entregue pelo `/admin/kits`.
- **Fotos**: upload pela API, processadas com SkiaSharp em variantes 480/1024/2048 `.webp`; consentimento obrigatório, sem biometria (ADR 0010/0016).
- **Publicação**: mutações em conteúdo público enfileiram `site_rebuild_requests`; `SiteRebuilder` dispara o deploy hook da Cloudflare (intervalo mínimo de 2 min; o cron em `/internal` pega o resto).
- **Calendário de jogos** (`docs/integracoes/espn.md`, ADR 0020, 0022 e 0023): a ESPN bloqueia o IP do Fly.io, então o workflow `fixtures.yml` (1×/dia) é quem busca: lê `GET /internal/fixtures/sources` (competições e URLs; a lista mora em `FixtureCompetitions`), baixa a temporada e `?fixture=true` de cada uma e entrega o JSON em `POST /internal/fixtures/sync`. A API (`EspnSchedule`) só interpreta e grava em `fixtures` (Brasileirão, Copa do Brasil, Sul-Americana, Campeonato Mineiro), sem corte de data. Competição ausente ou ilegível vai para `failedCompetitions` e o job fica vermelho. `Event.FixtureId` liga o evento ao jogo e, enquanto ligado, horário/adversário/campeonato vêm do sync (somente leitura; `UnlinkEventFixture` solta). Criar evento a partir do jogo: `CreateEvent` com `FixtureId`, título `Atlético x Adversário`. Nos testes, o sync recebe JSON no formato da ESPN (`Support/EspnJson.cs`).
- **Carteirinha**: QR assinado, verificado em `/card/$token` (ADR 0011). PDF em `/api/member/card.pdf`.
- **Google Wallet** (`docs/integracoes/google-wallet.md`): passe genérico com o mesmo QR, link `GET /api/member/card/google-wallet` (JWT RS256). Mudou algo que aparece no passe (nome, mensalidade, reemissão)? Chame `MemberWallet.SyncAsync(userId)` **depois** do `SaveChangesAsync` — ele nunca lança. O Google avisa quando o sócio salva/remove o passe em `POST /google-wallet/callback` (assinatura ECv2SigningOnly verificada em `GoogleWalletCallbackVerifier`) → `members.google_wallet_saved_at` (ADR 0019).
- **Apple Wallet** (`docs/integracoes/apple-wallet.md`, ADR 0037): `.pkpass` em `GET /api/member/card/apple-wallet` (mesmo QR e dados do passe do Google, no idioma da pessoa), assinado com o certificado do Pass Type ID (`AppleWalletSigner`, PKCS #7 com o intermediário WWDR G4 embutido em `Assets/AppleWallet`). O site mostra o botão no iPhone/iPad. Atualização automática: com `AppleWallet__WebServiceUrl` (`fly.toml`), o iPhone chama o web service do PassKit em `/apple-wallet/v1/...` e o `AppleWalletUpdates` avisa pelo APNs (`IApplePushSender`), chamado pelo `MemberWallet.SyncAsync`.

---

## Web (`apps/web/src`)

```
routes/         rotas por arquivo (TanStack Router). routeTree.gen.ts é gerado — nunca editar
  index.tsx     landing (loader SSR: GET /api/public/landing)
  sign-in.tsx   login por link mágico; sign-up/ (cadastro e confirmação)
  admin.tsx + admin/*      painel (ssr: false). events/ e posts/ com index, new, $id
  member.tsx + member/*    área do sócio (ssr: false)
  account.tsx (perfil de qualquer conta), group.tsx (convite do WhatsApp), privacy.tsx, unsubscribe.tsx
  join/ (index = tarifa, details, thanks), card/$token.tsx
components/     layout/ (SiteHeader, SiteFooter, NotFound), ui/ (Button, Logo, Crest, Clover, FlapTile, StatusPill...),
                boarding-pass/
features/       landing/ (componentes por seção + board-status), admin/ (ui/, hooks/useMe, forms), member/, membership/ (tarifas), account/ (menu da conta, perfil, exclusão)
lib/            api.ts (client com cookie, uploadPhoto; reexporta ApiError/unwrap/photoUrl do @galo/shared), time.ts, money.ts e phone.ts
                (reexportam o @galo/shared ligando o idioma da tela), cx.ts, use-now.ts
config/links.ts links externos
```

### Convenções

- **Endereços em inglês** (ADR 0030): caminhos, parâmetros, âncoras e nomes de arquivo de rota. Endereço antigo que sair do ar entra em `lib/legacy-routes.ts` (o `__root.tsx` redireciona com 301). Texto que a pessoa lê e comentários continuam em português.
- **Dois idiomas** (ADR 0031): todo texto de tela é uma mensagem do Paraglide, em `apps/web/messages/pt-BR.json` **e** `en.json` (um teste quebra se faltar chave ou variável); no código, `m.chave()` de `#/paraglide/messages.js`. Constante de módulo guarda a função (`label: m.nav_pubs`) ou usa getter, nunca o texto já traduzido. `<Link>` já cuida do `/en`; `<a href>`, `history` e `location` passam por `localePath` (`lib/locale.ts`). Datas e dinheiro pelo `intlLocale()`. Vale para todas as telas, admin incluído (mensagens dele com prefixo `adm_`).
- **Conteúdo em dois idiomas** (ADR 0032): texto curto de eventos, cidades, marcos, kit, benefícios e votações tem coluna `..En` opcional; no admin vai dentro de `EnglishFields`; a API devolve o inglês com o português de reserva. Texto novo desse tipo ganha o par. Notícias, fotos, locais e documentos têm um idioma só.
- Imports internos com o alias `#/` (ex.: `import { api, unwrap } from "#/lib/api"`).
- **Biome**: indentação com tab, aspas duplas, imports organizados. Rodar `npm run check -w apps/web` (ou `npx biome check --write`).
- TypeScript estrito (`noUnusedLocals`, `noUnusedParameters`, `verbatimModuleSyntax` → usar `import type`).
- Estilo com **CSS Modules** (`Xxx.module.css` ao lado do componente) usando só variáveis de `tokens.css` (gerado de `packages/tokens/src/tokens.ts`; o `styles.css` importa `@galo/tokens/tokens.css`) — **nada de hex solto** nos módulos. Novo token → `packages/tokens/src/tokens.ts` (+ `css.ts` se for só do site), `npm run tokens -w @galo/tokens` e `docs/DESIGN.md`.
- Dados da API: sempre `unwrap(api.GET|POST|PUT|DELETE("/api/...", { params: { path }, body }))` dentro de `useQuery`/`useMutation` do TanStack Query; tipos via `import type { Schemas } from "@galo/api-client"` (`Schemas["ListCitiesItem"]`). Nunca escrever tipos de resposta à mão nem usar `fetch` direto (exceção: upload multipart em `lib/api.ts`, que envia `X-Galo-Csrf`).
- Retorno de ação (`docs/DESIGN.md` → "Retorno de ações"): toda mutação que falha já mostra um aviso (`lib/query-client.ts`); para anunciar sucesso, `meta: { success: "..." }`; se a tela mostra o erro ao lado do botão, `meta: { inlineError: true }`. Botão de mutação usa `busy`/`busyLabel` (`BusyLabel` fora do admin). Query nova mostra `Skeleton`/`PageLoader` e `LoadError`. Saída para site de fora usa `useLeaving`.
- Erros: `const error = mutation.error instanceof ApiError ? mutation.error : null;` → `<Notice tone="error">{error.summary}</Notice>` e `error.field("campo")` no `<Field error=...>`.
- Edições enviam o `version` recebido; depois do sucesso, `queryClient.invalidateQueries({ queryKey: [...] })`. Na área do sócio, usar as chaves de `memberKeys` (`@galo/shared`).
- **Código compartilhado** (ADR 0034): lógica sem DOM que o app também vai usar (hooks de dados, chaves de query, regras de horário, dinheiro, telefone) nasce em `packages/shared`, não em `apps/web/src/lib`. Hooks dali pegam o client com `useApi()` (o `__root.tsx` envolve o site em `<ApiProvider client={api}>`). Texto traduzido fica no site: o pacote devolve códigos (ex.: `phoneLengthProblem`) e o site converte com `m.*`.
- Admin: telas com `PageHeader`, `Field` (`inputClass`/`textareaClass`), `AdminButton`, `Notice`, `Pager`, `PhotoPicker` e `admin.module.css`. Rótulos de enums em `features/admin/ui/labels.ts`. Nova tela de admin → arquivo em `routes/admin/` (slug em inglês: `benefits`, `venues`...) + item em `NAV` (ou `ADMIN_NAV`, se só admin) em `routes/admin.tsx`, com o rótulo num getter.
- Rotas autenticadas usam `ssr: false` e `useMe()` (retorna `null` sem sessão → `<Navigate to="/sign-in" />`); páginas privadas têm `robots: noindex`.
- Horários: sempre com `lib/time.ts` (`formatTime(date, "dublin" | "bh")` etc.) — exibir **Dublin e Brasília**, convertendo por fuso, nunca por diferença fixa (ADR 0009). Dinheiro com `lib/money.ts`.
- Testes Vitest para lógica pura (`*.test.ts` ao lado do arquivo, ex.: `lib/time.test.ts`, `features/landing/board-status.test.ts`).
- Fotos: `photoUrl(baseUrl, 480 | 1024 | 2048)`.
- `VITE_API_URL` define a API em produção; em dev, o navegador usa o proxy `/api` e o SSR chama `http://localhost:5137`.

---

## Decisões de arquitetura (resumo de `docs/adr/`)

Valem até um ADR novo substituí-las. Para mudar uma decisão: criar `docs/adr/NNNN-titulo.md` (Status/Data/Contexto/Decisão/Consequências), e adicioná-lo em `docs/adr/README.md`. ADRs são o registro do que foi decidido e quando: **nunca editar um ADR antigo**. Só o status muda, e só quando um ADR novo o substitui ("Substituído por NNNN"); um ADR que apenas complementa outro (ex.: 0017 sobre o 0011) não mexe no anterior.

| ADR | Decisão | O que isso exige no código |
|---|---|---|
| 0001 | Monorepo `apps/web`, `apps/api`, `packages/api-client`, `docs/` | Sem Nx/Turbo: só npm workspaces + `dotnet`. CI do GitHub Actions filtra por caminho |
| 0002 | Front em TanStack Start, TypeScript strict | `/member` e `/admin` só no navegador (`ssr: false`); páginas públicas buscam conteúdo na API (hoje a landing usa loader SSR em Workers). Base prevista: TanStack Query, CSS Modules + tokens (**sem MUI**), Fontsource, Vitest, Biome. Zod, React Aria, vite-plugin-pwa e Playwright+axe estão no ADR, mas **ainda não foram instalados**: adicionar quando forem usados |
| 0003 | .NET 10, um projeto só, Minimal APIs, Vertical Slice | Sem camadas Domain/Application/Infrastructure, sem MediatR, registro explícito via `MapGroup` (sem reflexão). Recursos transversais via endpoint filters. Tarefas agendadas via `/internal/*` + cron (sem Hangfire). Sem Native AOT |
| 0004 | Conteúdo no Postgres, editado no `/admin` | Papéis `admin`/`editor`/`socio`; histórico de alterações em toda entidade editável; publicar/despublicar regenera o site |
| 0005 | Postgres Neon (UE), EF Core 10 + Npgsql | Migrations aplicadas pelo bundle no `release_command` do Fly, **nunca no startup** |
| 0006 | Login por link mágico + cookie | Cookie `HttpOnly; Secure; SameSite=Lax`; **nada de token em `localStorage`**; CORS restrito; header anti-CSRF em mutações; front e API no mesmo domínio raiz |
| 0007 | Front na Cloudflare, API no Fly.io (`lhr`, suspende quando ocioso), arquivos no R2 | Segredos só em `fly secrets` e variáveis da Cloudflare, nunca no repo. A API pode estar fria no primeiro acesso |
| 0008 | Stripe é a fonte da verdade da mensalidade | Checkout + Customer Portal; nenhum dado de cartão passa pela API; webhook com assinatura verificada e idempotência (`stripe_events`); guardar só ids e status |
| 0009 | Horários em UTC, exibidos em Dublin e Brasília | `Intl` com `Europe/Dublin` e `America/Sao_Paulo`, nunca diferença fixa; indicar "(dia anterior)" quando a data muda; "Pôr na agenda" = `.ics` + Google Calendar; testar as viradas de horário de verão |
| 0010 | Fotos com consentimento, sem biometria | Remover EXIF/GPS; foto pública só com consentimento; "fotos em que apareço" por marcação manual com opt-in; **sem reconhecimento facial**; sócio pode exportar e excluir a conta (GDPR art. 15/17) |
| 0011 | Carteirinha com QR assinado; Wallet como extra | Na prática o token é do Data Protection (id + `card_key_version`; reemitir invalida) e o PDF sai do SkiaSharp. Google Wallet feito (0017); Apple Wallet pendente |
| 0012 | Escudo oficial do Atlético permitido | Só via `Crest.tsx`. A marca da torcida é a logo do Galo Irlanda (`Logo.tsx`; o monograma "GI" foi aposentado). Aviso legal no rodapé sempre |
| 0013 | Código CRA/MUI removido | Não reintroduzir MUI nem hash router; rotas antigas `/#/...` redirecionam |
| 0014 | Auth com tabelas próprias (substitui o Identity do 0006) | `users`, `user_roles`, `login_tokens` (só o SHA-256, 15 min, consumo atômico), `sessions` (`ITicketStore` próprio). Link aponta para `/sign-in?token=...` e o consumo é por **POST**, nunca em GET. Rate limit por IP e por e-mail; mesma resposta para e-mail desconhecido. Chaves do Data Protection no banco. Bootstrap do primeiro admin por `ADMIN_BOOTSTRAP_EMAIL` |
| 0015 | Convenções do modelo de dados | Ver "Modelo de dados" acima. Também: status decidido por humano é gravado e o que depende do relógio é derivado (post agendado = `published` com `published_at` futuro; selo "Embarcando" calculado no front). Mudanças que quebram compatibilidade são feitas em duas etapas (expandir → contrair) |
| 0016 | Upload de fotos pela API (substitui o upload direto do 0010) | `POST /api/admin/photos` multipart (JPEG/PNG/WebP, ≤ 20 MB, ≤ 40 MP) → SkiaSharp corrige orientação e recodifica em WebP 480/1024/2048 (`photos/{id}/{largura}.webp`), sem ampliar e **sem guardar o original**. A foto nasce privada; legenda, consentimento e publicação vêm no `PUT`. Exclusão: sai do ar na hora e o cron apaga os arquivos |
| 0017 | Google Wallet: passe genérico sincronizado (detalha o 0011) | Mesmo QR da carteirinha; link = JWT RS256 assinado pela API; `MemberWallet.SyncAsync` depois do `SaveChangesAsync` quando nome, mensalidade ou carteirinha mudam; falha do Google nunca derruba o fluxo; sem pacote nem tabela novos |
| 0018 | Primeiro deploy: produção única em galoirlanda.com | Só produção; site `galoirlanda.com` (Worker), API `api.galoirlanda.com` (Fly, CNAME sem proxy), fotos `fotos.galoirlanda.com` (R2); deploy por GitHub Actions na `main`; migrations pelo `release_command` (bundle); cron no GitHub Actions; sem deploy hook (landing é SSR); Stripe live; Google Wallet desligado |
| 0019 | Google Wallet: avisos de salvar/remover | Callback por classe (`GoogleWallet__CallbackUrl`, registrado com `POST /internal/google-wallet/setup`); assinatura verificada na API sem Tink; `members.google_wallet_saved_at`; o `PATCH` de sincronização não depende dele |
| 0020 | Jogos do Atlético sincronizados do TheSportsDB | Tabela `fixtures` (espelho, só o sync escreve) + `events.fixture_id`; título `Atlético x Adversário`; A fonte (TheSportsDB) foi substituída pelo 0022 e a fronteira `IFootballFixtures` saiu no 0023 |
| 0021 | Sync de jogos em lotes (substituído pelo 0022) | — |
| 0022 | Jogos do Atlético vindos da ESPN | temporada + `?fixture=true` por competição; `external_id` = `espn:{id}`; competições em `FixtureCompetitions` (Mineiro incluído, Libertadores desligada); sync numa requisição só; API não documentada: falha de uma competição não derruba as outras e jogo que some da fonte não é apagado |
| 0023 | ESPN buscada pelo workflow | A ESPN dá 403 ao IP do Fly.io: o `fixtures.yml` busca (`/sources` diz o quê) e envia o JSON ao `/sync`; a API só interpreta. Não chamar a ESPN de dentro da API |
| 0024 | Checks obrigatórios em PR | `ci.yml` roda na PR e no deploy |
| 0025 | Planos de sócio e kit (complementa o 0008) | Preços lidos do Stripe (um id por preço); `subscriptions.billing_interval`; `kit_orders` separado da assinatura; assinatura em aberto não abre outra; quem volta reaproveita o cliente do Stripe |
| 0026 | Contas sem pagamento | Conta = usuário sem papel; cadastro confirmado por link (`signup_requests`), Turnstile, perfil em `users`, endpoints em `/api/account`; checkout sem login recusa e-mail já cadastrado |
| 0027 | WhatsApp só para contas | A API pública não envia o link; `GET /api/account/whatsapp` |
| 0028 | Novidades e exclusão de conta | Consentimento separado e desmarcado; exclusão anonimiza; `newsletter_subscribers`; `/privacy` com `privacy@galoirlanda.com` |
| 0029 | Telefone com código do país | `PhoneInput` no site e `PhoneRules` na API (libphonenumber); guardar em E.164 |
| 0030 | Rotas e nomes em inglês | Web e API em inglês; endereços antigos redirecionam para sempre; `/api/socio`, `/api/conta` e o papel `socio` já saíram: hoje é `member` |
| 0031 | Português e inglês, com Paraglide | `pt-BR` sem prefixo, inglês em `/en`; mensagens nos dois JSON; `src/paraglide` é gerado (não versionar) e compilado por `npm run messages`; conteúdo do admin em português, com inglês opcional (0032) |
| 0032 | Verificação em inglês; votações bilíngues | O QR aponta para `/en/card/{token}` e `/card/{token}` redireciona; os campos opcionais em inglês incluem as votações |
| 0033 | App nativo da área do sócio | React Native + Expo, iOS primeiro; admin fica no web. Plano em `docs/mobile/plano-app-nativo.md` |
| 0034 | Estrutura do app e pacotes compartilhados | `packages/shared` (sem DOM) e `packages/tokens` (fonte dos tokens); Biome e tsconfig na raiz; API muda só de forma aditiva; arquivos gerados em conflito: fica o da `main` e gera de novo |
| 0035 | Sessão no app nativo | Token opaco no Keychain, `Authorization: Bearer`, Universal Links, código de 6 dígitos no e-mail |
| 0036 | Sem compra no app (substituído pelo 0042) | — |
| 0037 | Apple Wallet pelo site | `.pkpass` assinado pela API, mesmo QR e dados do Google; botão no iPhone/iPad; segredos `AppleWallet__Certificate|CertificatePassword`; passe atualizado pelo web service do PassKit + APNs |
| 0038 | Cron pela Cloudflare | Worker `apps/cron` de hora em hora chama `/internal/cron/tick`; `cron.yml` só à mão; testes em `check:packages`/`test:packages` |
| 0039 | Entrar com Google e Apple | OpenID Connect em `/auth/{provedor}/...` (fora de `/api`); conta por `external_logins` ou e-mail verificado; sem conta, cria sem telefone; sem credenciais o botão some |
| 0040 | Entrada e contas no app | Apple e Google com `id_token` validado pela API; e-mail com link e código de 6 dígitos; conta nova no app só por Apple/Google; revogar o Sign in with Apple na exclusão antes de publicar |
| 0041 | Revogar o Sign in with Apple | Refresh token cifrado em `apple_tokens` (um por `client_id`), revogado no `DeleteAccount`; falha da Apple não impede entrar nem excluir |
| 0042 | Adesão no app pelo Stripe (substituído pelo 0044) | — |
| 0043 | Loja própria | Catálogo no admin, desconto de sócio em % por produto, Stripe Checkout, retirada ou correio (Irlanda), camiseta em lote; ver `docs/loja/plano-loja.md` |
| 0044 | Adesão no app pela Apple | Só planos sem kit; API confere o JWS até a raiz da Apple; `subscriptions.store`; exclusão avisa em vez de barrar; kit e loja continuam no Stripe |

## Identidade visual e regras do produto (resumo de `docs/DESIGN.md`)

**Conceito "Painel de Embarque"**: cada jogo é um "voo" de volta pra BH. Linguagem de aeroporto (painel de partidas, portão, cartão de embarque, bagagem, escalas) com calor humano: fotos reais, texto mineiro e anotações escritas à mão. Telas de referência em `docs/layout/` (Landing-A = landing, Landing-A1 = área do sócio; sufixo `-m` = mobile 390 px).

### Cores (usar sempre as variáveis de `styles/tokens.css`)

| Token | Hex | Uso |
|---|---|---|
| bg | `#121110` | Fundo (preto quente, não preto puro) |
| bg-deep | `#0B0B0A` | Painel de partidas, seção de fotos |
| surface | `#1C1B19` | Cards |
| line / line-strong | `#2A2826` / `#3D3A35` | Bordas e divisores |
| text / paper | `#F4F1EA` | Texto principal e fundos claros ("papel") |
| text-soft | `#D3CEC4` | Parágrafos |
| muted | `#A8A398` | Legendas, labels |
| amber | `#F5A524` | **Ação e tempo**: horários, CTA, "Embarcando", anotações à mão |
| green | `#3A9D68` | Verde-trevo: **Irlanda e pertencimento** (trevo, "Confirmado", "Em dia", selo DUB ⇄ CNF) |
| green-deep | `#1E5C3C` | Verde sobre papel ("DUB", selo "Sócio ativo" na carteirinha) |
| green-wash | `#17241C` | Só fundo: o "feltro de sinuca" do painel de partidas |
| tricolor | verde / papel / âmbar | Faixa fina no topo da carteirinha e no rodapé |
| ink-muted | `#6B665C` | Labels sobre fundo claro |

- **Nunca usar azul** (remete ao Cruzeiro). Única exceção: a arte oficial do Google e da Apple (`apps/web/src/assets/wallet` e `sign-in`, sem editar).
- Verde **nunca** em botão, horário, bloco grande saturado ou com cara de fintech. O âmbar manda em tudo que é hora e ação.

### Tipografia
- **Young Serif**: títulos e números grandes.
- **Figtree** (400–800): texto e interface; `font-variant-numeric: tabular-nums` em horários.
- **Reenie Beanie**: anotação à mão, **no máximo 1 por seção**.

### Componentes
- Botões em pílula (`border-radius: 999px`), altura 48–52 px. Primário âmbar com texto escuro; secundário com contorno; terciário como link sublinhado.
- Cards com raio 20–26 px.
- Plaquinha split-flap (`FlapTile`): `linear-gradient(#262421 0 49%, #0B0B0A 49% 51%, #1F1D1B 51%)`, raio 8 px.
- Status em pílulas (`StatusPill`): âmbar cheio ("Embarcando"), contorno claro ("Confirmado"), contorno apagado ("14 de 20 vagas"), tracejado ("Em votação").
- Toques humanos: fotos/cartões levemente rotacionados (±1,5–3°), selo "DUB ⇄ CNF · 9.000 km de saudade", cartão de embarque com picote tracejado.
- Placeholder de foto: listras `repeating-linear-gradient(135deg, #24221F 0 14px, #1E1C1A 14px 28px)` com legenda do que deve ir ali.
- Trevo desenhado à mão de **3 folhas** (`Clover.tsx`); o de 4 folhas só como piada pontual.

### Layout responsivo
- Container `max-width: 1240px`, padding lateral `clamp(16px, 4vw, 56px)`; tamanhos com `clamp()`, grids `repeat(auto-fit, minmax(...))`, `flex-wrap`.
- Mobile (≤ 480 px): painel de partidas vira cartões empilhados; cidades e benefícios viram carrossel horizontal; linha do tempo vertical; área do sócio com barra fixa embaixo (Carteirinha · Jogos · Votações · Perfil).

### Estrutura das páginas
- **Landing**: Header → Hero ("O Galo nunca joga sozinho." + "nem às 2 da manhã em Dublin.") → Painel de partidas (relógios BH/Dublin) → Portão 01 (próximo jogo, "Tô dentro" / "Pôr na agenda") → Três portões (DUB, ORK, GWY) → Da Torcida (notícias) → Bagagem de mão (fotos) → Escalas (1908, 1950, 1971, 2013, 2021) → Seja sócio → Footer ("Eu acredito. Em qualquer fuso." + aviso legal).
- **Área do sócio**: saudação ("Bom dia, [Nome]." / "ou boa madrugada, né") · carteirinha em cartão de embarque com QR · próximo embarque com RSVP (Vou / Talvez / Não vou) · meus embarques · mensalidade e recibos · votações · benefícios · fotos em que o sócio aparece · documentos · indicar amigo.

### Regras do produto (não negociáveis)
- **Horário sempre duplo**: Dublin + Brasília.
- **Não inventar dados**: placeholders `[Adversário]`, `[Pub parceiro]`, `€[valor]`, `[X]%`, `[dd/mm]` até ter informação real; confirmar fatos históricos em fonte oficial antes de publicar.
- **Aviso legal no rodapé**: "Torcida independente de atleticanos na Irlanda. Sem vínculo oficial com o Clube Atlético Mineiro."
- **Tom** mineiro, bem-humorado e de gente, nunca corporativo.
- **Site primeiro; app nativo para a área do sócio** (ADR 0033): o site faz tudo; o app (Expo, iOS primeiro) acrescenta o que só o nativo permite. Feature nova do sócio responde "vai pro app também?".
- **Fotos reais > ilustração**: o layout precisa funcionar com fotos de celular imperfeitas.
- **Acessibilidade**: alvos ≥ 44 px, contraste alto, funcionar a partir de 360 px.
- **Editável por voluntários**: todo conteúdo novo do site (jogos, notícias, fotos, benefícios...) precisa ser gerenciável pelo `/admin`.

### Fases e pendências
- Fases 0–3 entregues (admin + site, área do sócio, mensalidade Stripe, votações/benefícios/marcação de fotos). Google Wallet em produção desde 2026-12-02. Apple Wallet pelo site, com atualização automática (ADR 0037).
- Pendências fora do código: domínio (`.com`/`.ie`, necessário para o login em produção), titular da conta Stripe, ensaio fotográfico real para substituir os placeholders.

## Git

- Commits seguem o padrão do Bruno (ver `git log --author=Bruno`):
  - Título em inglês, Conventional Commits, minúsculo, imperativo, sem ponto final: `feat(api): ...`, `feat(web): ...`, `fix(web): ...`; `docs: ...` e `chore: ...` sem escopo. Feature que mexe nos dois lados: de preferência um commit por lado (`feat(api)` e depois `feat(web)`); um ajuste pequeno do outro lado pode ir como item `- API: ...` no corpo.
  - Corpo em lista com `- `, quebrado em ~72 colunas (continuação recuada com 2 espaços): o que mudou, por área; cita docs/ADRs atualizados e, na API, quantos testes novos ("5 new integration tests (71 total)").
  - Rodapé só com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` (sem a linha `Claude-Session`).
- O repositório guarda finais de linha LF; não converter arquivos inteiros para CRLF (diffs gigantes sem mudança real).
