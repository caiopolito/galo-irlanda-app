# Deploy em produção

Decisão: [ADR 0018](adr/0018-deploy-producao.md). Um ambiente só (produção), deploy pelo GitHub Actions a cada push na `main`.

| Peça | Onde | Endereço |
|---|---|---|
| Site, área do sócio e admin | Cloudflare Workers (`apps/web`) | https://galoirlanda.com (e `www`) |
| API | Fly.io, app `galo-irlanda-api`, região `lhr` (`apps/api`) | https://api.galoirlanda.com |
| Banco | Neon (UE) | — |
| Fotos e documentos | Cloudflare R2, bucket `galo-irlanda-fotos` | https://fotos.galoirlanda.com |
| Backup do banco | GitHub Actions (`backup.yml`, todo dia) → R2, bucket privado `galo-irlanda-backups` | [`backup.md`](backup.md) |
| E-mail | Resend, domínio `galoirlanda.com` | — |
| Mensalidade | Stripe (**live**) | webhook em https://api.galoirlanda.com/stripe/webhook |
| Tarefas periódicas | Cloudflare Worker `galo-irlanda-cron` (`apps/cron`, de hora em hora, [ADR 0038](adr/0038-cron-pela-cloudflare.md)) | `POST /internal/cron/tick` |
| Calendário de jogos | GitHub Actions (`fixtures.yml`, todo dia 07:30 UTC) | `GET /internal/fixtures/sources` e `POST /internal/fixtures/sync` (a ESPN é buscada pelo workflow) |

Configuração que não é segredo fica no [`apps/api/fly.toml`](../apps/api/fly.toml) (`[env]`). Segredos ficam em `apps/api/.env.production` (gitignorado), enviados ao Fly com `fly secrets set` (só as linhas `NOME=valor` preenchidas; ver passo 5).

## Primeira vez (na ordem)

### 1. Domínio na Cloudflare
1. Cloudflare → **Add a domain** → `galoirlanda.com` (plano Free) → troque os nameservers no registrador pelos que a Cloudflare indicar.
2. O domínio apontava para o GitHub Pages antigo: em GitHub → repositório → **Settings → Pages**, remova o custom domain e desative o Pages. Na Cloudflare, apague registros antigos de `galoirlanda.com`/`www` que apontem para o GitHub (os domínios do Worker são criados no passo 6).
3. Confira que os registros do **Resend** (SPF, DKIM, DMARC) continuam na zona da Cloudflare depois da troca de nameservers.

### 2. Cloudflare R2 (fotos)
1. R2 → **Create bucket** `galo-irlanda-fotos` (localização: Europa).
2. Bucket → **Settings → Custom Domains → Connect** `fotos.galoirlanda.com`.
3. R2 → **Manage API tokens → Create API token**: permissão *Object Read & Write*, só neste bucket. Anote **Access Key ID**, **Secret Access Key** e o **Account ID** (aparece na página do R2).

### 3. Stripe (live)
1. Ative a conta para cobranças reais (dados da conta e do banco).
2. Em **live mode**: crie os produtos e os quatro preços de [`integracoes/stripe.md`](integracoes/stripe.md) → copie os `price_...`.
3. **Developers → API keys** → secret key `sk_live_...` (ou uma restricted key).
4. **Developers → Webhooks → Add endpoint** `https://api.galoirlanda.com/stripe/webhook`, eventos `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `customer.subscription.created`, `customer.subscription.updated`, `customer.subscription.deleted` → copie o **signing secret** `whsec_...`.
5. **Settings → Billing → Customer portal**: salve a configuração em live mode (o botão "Pagamentos" da área do sócio depende dele).

### 4. Segredos da API
Preencha `apps/api/.env.production` (Neon e Resend já estão lá):
- `ADMIN_BOOTSTRAP_EMAIL`: seu e-mail (vira o primeiro admin no primeiro boot).
- `Internal__Secret`: um valor aleatório longo. No PowerShell 7: `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`.
- `Stripe__SecretKey`, `Stripe__WebhookSecret` e `Stripe__Prices__Monthly|Yearly|KitMonthly|KitYearly`: valores **live** do passo 3.
- `Storage__R2*`: os valores do passo 2.
- `AppleWallet__Certificate` e `AppleWallet__CertificatePassword`: o `.p12` do Pass Type ID em base64 (`base64 -i galo-pass.p12 | tr -d '\n'`) e a senha ([`integracoes/apple-wallet.md`](integracoes/apple-wallet.md)). Sem eles, o botão do Apple Wallet fica "em breve".
- `Auth__Google__ClientId`, `Auth__Google__ClientSecret`, `Auth__Apple__KeyId`, `Auth__Apple__PrivateKey`: entrar com Google e Apple ([`integracoes/login-social.md`](integracoes/login-social.md)). Sem eles, o botão não aparece.
- `Sentry__Dsn`: erros da API ([`monitoring.md`](monitoring.md)). Sem ele, fica desligado.
- `Turnstile__SecretKey`: Cloudflare → **Turnstile → Add widget** (hosts `galoirlanda.com` e `www.galoirlanda.com`, modo *Managed*) → *secret key*. A *site key* vai no GitHub (passo 7).

### 5. Fly.io
```powershell
iwr https://fly.io/install.ps1 -useb | iex    # o `winget install flyctl` falhou; reabra o terminal depois
fly auth login
cd apps/api
fly apps create galo-irlanda-api          # se o nome estiver em uso, troque aqui e no fly.toml
# Segredos como argumentos: pelo pipe (stdin) o PowerShell põe um BOM no primeiro nome e o Fly recusa.
$pairs = Get-Content .env.production | Where-Object { $_ -match '^[A-Za-z_]\w*=.+' }
fly secrets set --stage @pairs
fly secrets list                           # confira os nomes (os valores não aparecem)
fly deploy                                 # build, migrations no Neon (release_command) e subida
fly certs add api.galoirlanda.com
```
- O primeiro `fly deploy` cria **2 máquinas** (alta disponibilidade). Com `auto_stop_machines = "suspend"` a segunda fica suspensa quase sempre e custa centavos; `fly scale count 1` deixa só uma.
- O `fly certs add` mostra os registros DNS a criar — no nosso caso **A** e **AAAA** para `api` (pode ser um CNAME para `galo-irlanda-api.fly.dev`; use um ou outro, nunca os dois). Na Cloudflare, crie-os com o proxy **desligado (nuvem cinza, "DNS only")**: com o proxy ligado o Fly não emite o certificado e o IP real do visitante se perde. Confira com `fly certs show api.galoirlanda.com` e abra https://api.galoirlanda.com/health.

### 6. Cloudflare Workers (site)
1. My Profile → **API Tokens → Create Token** → modelo **Edit Cloudflare Workers** (conta e zona `galoirlanda.com`). Anote o token e o **Account ID**.
2. O primeiro deploy do site sai pelo GitHub Actions (passo 8) e cria os domínios `galoirlanda.com` e `www.galoirlanda.com` (definidos no `apps/web/wrangler.jsonc`).

### 7. Segredos do GitHub
Repositório → **Settings → Secrets and variables → Actions → New repository secret**:

| Nome | Valor |
|---|---|
| `FLY_API_TOKEN` | `fly tokens create deploy -a galo-irlanda-api` |
| `CLOUDFLARE_API_TOKEN` | token do passo 6 |
| `CLOUDFLARE_ACCOUNT_ID` | Account ID da Cloudflare |
| `INTERNAL_SECRET` | o mesmo `Internal__Secret` do passo 4 |
| `TURNSTILE_SITE_KEY` | *site key* do widget do Turnstile (pública; o deploy do site falha sem ela) |

### 8. Primeiro deploy completo
Faça o merge da branch de trabalho na `main` (PR). O workflow **Deploy** roda os testes, publica a API e depois o site. O Worker de **cron** é publicado junto e passa a rodar de hora em hora.

### 9. Conferência
- https://galoirlanda.com abre a landing (vazia até cadastrar conteúdo no admin).
- https://galoirlanda.com/sign-in com o `ADMIN_BOOTSTRAP_EMAIL`: o link chega por e-mail (Resend) e o `/admin` abre.
- `/admin/settings`: conteúdo e entrega do kit; cidades, eventos e fotos (upload vai para o R2 e aparece em `fotos.galoirlanda.com`).
- `/join` com um cartão real (dá para reembolsar no Stripe depois): o webhook cria o sócio e a carteirinha aparece em `/member`.
- GitHub → Actions → **Cron** → *Run workflow*: termina verde. Na Cloudflare → Workers → `galo-irlanda-cron`, as execuções agendadas aparecem sem erro.

## Dia a dia
- A `main` só aceita PR com os checks verdes (ruleset, [ADR 0024](adr/0024-checks-obrigatorios-em-pr.md)): `CI` roda na PR e de novo antes do deploy.
- Push/merge na `main` → deploy automático. Deploy manual: Actions → **Deploy** → *Run workflow*, ou `fly deploy` em `apps/api`.
- Mudou um segredo: edite `.env.production` e, em `apps/api`, rode as duas linhas `$pairs = ...` e `fly secrets set @pairs` do passo 5 (sem `--stage`: aplica e reinicia as máquinas).
- Logs: `fly logs -a galo-irlanda-api`; Cloudflare → Workers → `galo-irlanda-web` → Logs.
- Migration nova entra sozinha no próximo deploy (`release_command`). Se ela falhar, o deploy para e a versão anterior continua no ar.

## Depois
- **Apple Wallet** ([ADR 0037](adr/0037-apple-wallet-pelo-site.md)): conta do Apple Developer Program com Team ID `7R26LNGG2A`; Pass Type ID `pass.com.galoirlanda.card`. Segredos `AppleWallet__Certificate` e `AppleWallet__CertificatePassword` no Fly. **O certificado do Pass Type ID vence em 03/01/2028** (renovar antes; quem renova: o titular da conta da Apple). Vencido, os passes deixam de se atualizar também. O endereço do web service (`AppleWallet__WebServiceUrl`) fica no `fly.toml` (passos em [`integracoes/apple-wallet.md`](integracoes/apple-wallet.md#renovação)).
- **Google Wallet**: ativo desde 2026-12-02 (`GoogleWallet__IssuerId`, `GoogleWallet__ServiceAccountEmail`, `GoogleWallet__PrivateKey` no Fly; `GoogleWallet__CallbackUrl` no `fly.toml`). Avisos de salvar/remover: depois do deploy, rodar uma vez `POST /internal/google-wallet/setup` (passo 6 de [`integracoes/google-wallet.md`](integracoes/google-wallet.md)).
- **Calendário de jogos**: o workflow **Fixtures** usa o mesmo `INTERNAL_SECRET` do cron; não há segredo novo (a API da ESPN não usa chave). Depois do primeiro deploy, rode o workflow à mão para carregar a temporada (busca na ESPN pelo próprio workflow, uns 20 segundos). Detalhes: [`integracoes/espn.md`](integracoes/espn.md).
- **Observabilidade** ([`monitoring.md`](monitoring.md)): erros da API no Sentry e site no ar pelo UptimeRobot; faltam erros do site, OpenTelemetry e alerta de cobrança do Fly.
