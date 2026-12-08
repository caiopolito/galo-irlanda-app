# Architecture Decision Records

Decisões de arquitetura do Galo Irlanda. Cada ADR registra o contexto, a decisão e as consequências. Para mudar uma decisão, crie um ADR novo que substitua o anterior (não reescreva o histórico).

| # | Decisão | Status |
|---|---|---|
| [0001](0001-monorepo.md) | Monorepo com `apps/web`, `apps/api` | Aceito |
| [0002](0002-frontend-tanstack-start.md) | Frontend em TanStack Start (React + Vite) | Aceito |
| [0003](0003-backend-dotnet-vsa-enxuta.md) | Backend .NET 10 com Vertical Slice enxuta | Aceito |
| [0004](0004-conteudo-no-backend-admin-react.md) | Conteúdo no backend, gerenciado por painel admin em React | Aceito |
| [0005](0005-dados-postgres-neon.md) | Postgres gerenciado na UE (Neon) com EF Core | Aceito |
| [0006](0006-auth-magic-link-cookie.md) | Login por link mágico + cookie de sessão no mesmo site | Aceito (Identity substituído por 0014) |
| [0007](0007-hospedagem-cloudflare-fly.md) | Front na Cloudflare, API no Fly.io | Aceito |
| [0008](0008-pagamentos-stripe.md) | Stripe como fonte da verdade da mensalidade | Aceito |
| [0009](0009-fuso-horario-utc.md) | Horários em UTC, exibidos em Dublin e Brasília | Aceito |
| [0010](0010-fotos-r2-consentimento.md) | Fotos no R2, com consentimento e sem biometria | Aceito (upload substituído por 0016) |
| [0011](0011-carteirinha-wallet.md) | Carteirinha com QR assinado; Wallet como extra | Aceito |
| [0012](0012-uso-escudo-oficial.md) | Uso do escudo oficial do Atlético no layout | Aceito |
| [0013](0013-remocao-codigo-legado.md) | Remoção do código CRA/MUI existente | Aceito |
| [0014](0014-auth-tabelas-proprias.md) | Login com tabelas próprias, sem ASP.NET Identity | Aceito |
| [0015](0015-convencoes-modelo-de-dados.md) | Convenções do modelo de dados | Aceito |
| [0016](0016-upload-de-fotos-pela-api.md) | Upload de fotos pela API, processadas com SkiaSharp | Aceito |
| [0017](0017-google-wallet-passe-sincronizado.md) | Carteirinha no Google Wallet: passe genérico sincronizado com a mensalidade | Aceito |
| [0018](0018-deploy-producao.md) | Primeiro deploy: produção única em galoirlanda.com, GitHub Actions e Stripe live | Aceito (cron substituído por 0038) |
| [0019](0019-google-wallet-avisos-de-salvar-e-remover.md) | Google Wallet: avisos de salvar e remover o passe | Aceito |
| [0020](0020-jogos-sincronizados-thesportsdb.md) | Jogos do Atlético sincronizados do TheSportsDB | Aceito (fonte substituída por 0022) |
| [0021](0021-sync-de-jogos-em-lotes.md) | Sync de jogos em lotes (a Cloudflare corta respostas acima de ~100 s) | Substituído por 0022 |
| [0022](0022-jogos-da-espn.md) | Jogos do Atlético vindos da ESPN (substitui a fonte do 0020 e o 0021) | Aceito (quem busca: 0023) |
| [0023](0023-espn-buscada-pelo-workflow.md) | ESPN buscada pelo workflow do GitHub Actions, porque bloqueia o IP do Fly.io | Aceito |
| [0024](0024-checks-obrigatorios-em-pr.md) | Testes e checagens obrigatórios em PR para a `main` (`ci.yml` reaproveitado pelo deploy) | Aceito |
| [0025](0025-planos-de-socio-e-kit.md) | Planos de sócio (mensal e anual, com ou sem kit) e entrega do kit | Aceito |
| [0026](0026-contas-sem-pagamento.md) | Contas sem pagamento: cadastro por link, perfil no usuário, Turnstile | Aceito (telefone obrigatório revisto em 0039) |
| [0027](0027-whatsapp-so-para-contas.md) | Grupo do WhatsApp só para quem tem conta | Aceito |
| [0028](0028-newsletter-e-exclusao-de-conta.md) | Consentimento para novidades e exclusão de conta | Aceito |
| [0029](0029-telefone-com-codigo-do-pais.md) | Telefone com código do país, conferido por país e guardado em E.164 | Aceito |
| [0030](0030-rotas-e-nomes-em-ingles.md) | Rotas e nomes em inglês, com redirecionamento dos endereços antigos | Aceito |
| [0031](0031-site-em-portugues-e-ingles.md) | Site em português (padrão) e inglês (`/en`), com Paraglide | Aceito |
| [0032](0032-verificacao-em-ingles-e-votacoes-bilingues.md) | Verificação da carteirinha sempre em inglês; votações com texto em inglês opcional | Aceito |
| [0033](0033-app-nativo-da-area-do-socio.md) | App nativo (React Native + Expo) para a área do sócio, iOS primeiro | Aceito |
| [0034](0034-estrutura-do-app-e-pacotes-compartilhados.md) | Estrutura do app: `apps/mobile` com UIs separadas e pacotes compartilhados | Aceito |
| [0035](0035-sessao-no-app-nativo.md) | Sessão no app nativo: token no Keychain, Bearer e Universal Links | Aceito |
| [0036](0036-sem-compra-dentro-do-app.md) | Sem compra dentro do app na primeira versão | Substituído por 0042 |
| [0037](0037-apple-wallet-pelo-site.md) | Carteirinha no Apple Wallet pelo site: `.pkpass` assinado pela API (estático; depois PassKit + APNs) | Aceito |
| [0038](0038-cron-pela-cloudflare.md) | Tarefas periódicas por um Worker com Cron Trigger de hora em hora (o agendamento do GitHub atrasava) | Aceito |
| [0039](0039-entrar-com-google-e-apple.md) | Entrar com Google e Apple; conta criada na hora, sem telefone; link por e-mail continua | Aceito |
| [0040](0040-entrada-e-contas-no-app.md) | No app: entrar com Apple, Google ou e-mail (link e código de 6 dígitos); conta nova só por Apple ou Google | Aceito |
| [0041](0041-revogar-o-sign-in-with-apple-na-exclusao.md) | Guardar o refresh token da Apple (cifrado) e revogar o acesso ao excluir a conta | Aceito |
| [0042](0042-adesao-no-app-pelo-stripe.md) | Adesão dentro do app pelo Stripe Checkout (substitui o 0036) | Substituído por 0044 |
| [0043](0043-loja-de-produtos-proprios.md) | Loja própria no site e no app: catálogo no admin, Stripe Checkout, retirada ou correio | Aceito |
| [0044](0044-adesao-no-app-pela-apple.md) | Adesão no app pela assinatura da Apple, só nos planos sem kit (substitui o 0042) | Aceito |

## Modelo

```markdown
# NNNN. Título

- Status: Proposto | Aceito | Substituído por NNNN
- Data: AAAA-MM-DD

## Contexto
## Decisão
## Consequências
```
