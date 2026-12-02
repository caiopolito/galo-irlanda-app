# 0018. Primeiro deploy: produção única em galoirlanda.com, GitHub Actions e Stripe live

- Status: Aceito
- Data: 2026-12-02

## Contexto
O código das fases 0–3 está pronto e testado localmente. O [ADR 0007](0007-hospedagem-cloudflare-fly.md) previa Cloudflare + Fly.io com ambientes `staging` e `prod`; o [0002](0002-frontend-tanstack-start.md) previa páginas públicas pré-renderizadas e regeradas por *deploy hook*; o [0003](0003-backend-dotnet-vsa-enxuta.md) deixava o cron entre GitHub Actions e Cloudflare. O login (ADR 0006/0014) exige site e API no mesmo domínio. O domínio `galoirlanda.com` é da torcida (já apontava para o GitHub Pages antigo). A conta de emissor do Google Wallet ainda está em revisão.

## Decisão
- **Um ambiente só: produção.** Um app no Fly (`galo-irlanda-api`, `lhr`, 1 máquina `shared-cpu-1x` 512 MB que suspende sem acesso), um Worker na Cloudflare (`galo-irlanda-web`), um banco no Neon. `staging` fica para quando houver mais gente mexendo no código.
- **Domínio**: site em `galoirlanda.com` e `www` (domínios do Worker), API em `api.galoirlanda.com` (CNAME para o Fly, **sem proxy** da Cloudflare, para o certificado do Fly e o `Fly-Client-IP`), fotos em `fotos.galoirlanda.com` (domínio público do bucket R2 `galo-irlanda-fotos`). DNS na Cloudflare.
- **Stripe em live desde o início** (sem passar pelo sandbox online). O sandbox continua para desenvolvimento local.
- **Deploy pelo GitHub Actions** a cada push na `main`: testes da API e checagens do front, depois a API (`flyctl deploy` com build remoto) e então o site (`wrangler deploy`). `VITE_API_URL` entra no build do site.
- **Migrations** num executável (`dotnet ef migrations bundle`) dentro da imagem, rodado pelo `release_command` do Fly antes de trocar as máquinas — nunca no startup (ADR 0005).
- **Imagem** `aspnet:10.0-noble-chiseled-extra` (sem shell nem root, com ICU e tzdata), ReadyToRun. `ENTRYPOINT []` (a imagem base traz `dotnet` como entrypoint) e o comando da API no `CMD`, porque o `release_command` do Fly só substitui o `CMD`.
- **Cron** a cada 15 min pelo GitHub Actions (`POST /internal/cron/tick` com `X-Internal-Secret`).
- **Sem deploy hook**: a landing é renderizada no Worker a cada acesso (loader SSR chamando a API), não pré-renderizada no build, então conteúdo novo aparece sem rebuild. `Cloudflare__DeployHookUrl` fica vazio (a API só registra no log).
- **Configuração**: o que não é segredo (URL do site, origens do CORS, remetente do e-mail, provedor de armazenamento) fica no `fly.toml`; segredos no Fly via `fly secrets set`, a partir de `apps/api/.env.production` (gitignorado).
- **Google Wallet desligado** em produção até o Google aprovar o *publishing access* (sem `GoogleWallet__*`, o botão fica "em breve").

## Consequências
- Passo a passo das contas e segredos: [`docs/deploy.md`](../deploy.md).
- Sem `staging`, uma mudança só é vista online depois de ir para a `main`: os testes no workflow são a barreira. Mudanças arriscadas no Stripe devem ser testadas antes no sandbox local.
- A `main` passa a ser a branch de produção (antes guardava o app CRA antigo). O GitHub Pages do domínio precisa ser desligado.
- Cada acesso à landing chama a API; com a máquina suspensa, o primeiro acesso depois de um tempo parado leva ~1 s a mais. Se pesar, cache no Worker ou voltar à pré-renderização (0002).
- O cron acorda a máquina do Fly a cada 15 min, o que reduz o tempo suspenso (custo um pouco maior, ainda pequeno).
- Pendentes do 0005/0007: backup diário do banco no R2 e observabilidade (Sentry, uptime).
