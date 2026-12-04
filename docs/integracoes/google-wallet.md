# Google Wallet — carteirinha no celular

Decisões: [ADR 0011](../adr/0011-carteirinha-wallet.md) (Google Wallet primeiro; Apple Wallet depois) e [ADR 0017](../adr/0017-google-wallet-passe-sincronizado.md) (passe genérico sincronizado).

Situação (2026-12-02): *publishing access* aprovado pelo Google; **ativo em produção** e testado (salvar o passe, sincronização). O passe se apresenta como carteirinha de sócio ("Galo Irlanda" / "Sócio"), não como cartão de embarque.

## Como funciona

- O sócio clica em **Adicionar ao Google Wallet** em `/member`. O front chama `GET /api/member/card/google-wallet`, que devolve um link `https://pay.google.com/gp/v/save/{JWT}`; o JWT é assinado (RS256) com a chave da conta de serviço e traz a classe e o passe. O Google cria os dois se ainda não existirem.
- **Passe genérico**: id `{IssuerId}.socio-{userId}`, classe `{IssuerId}.socio-galo-irlanda`. Mostra nome, nº de sócio, mensalidade (Em dia / Pendente / Encerrada), validade (fuso de Dublin), o aviso legal e um link para a área do sócio.
- **Idioma** ([ADR 0031](../adr/0031-site-em-portugues-e-ingles.md)): o passe inteiro sai no idioma guardado na conta (sem um, o link usa o da tela); trocar o idioma pelo menu atualiza o passe. O QR aponta sempre para a verificação em inglês, `/en/card/{token}` ([ADR 0032](../adr/0032-verificacao-em-ingles-e-votacoes-bilingues.md)).
- **QR = o mesmo da carteirinha** (`/en/card/{token}`). O pub parceiro continua conferindo a situação ao vivo pelo QR; o passe é só a forma de mostrar.
- **Sincronização** (`MemberWallet.SyncAsync`): depois do `SaveChangesAsync`, a API faz `PATCH genericObject` quando
  - o Stripe muda a assinatura (webhook) — pagamento atrasado, renovação, cancelamento (`EXPIRED`);
  - o admin reemite a carteirinha (o QR antigo deixa de valer; o passe ganha o novo);
  - o sócio muda o nome no perfil ou o idioma no menu.
  Se o sócio nunca salvou o passe, o Google responde 404 e nada acontece. Falha do Google nunca derruba a operação: vira log de aviso.
- Sem configuração, o botão aparece como "em breve" e o endpoint responde 503. No iPhone o botão também fica "em breve" (Apple Wallet pendente).
- **Avisos de salvar/remover** ([ADR 0019](../adr/0019-google-wallet-avisos-de-salvar-e-remover.md)): o Google chama `POST /google-wallet/callback` quando o sócio salva (`save`) ou remove (`del`) o passe. A API confere a assinatura (ECv2SigningOnly, chaves raiz de `https://pay.google.com/gp/m/issuer/keys`) e grava/limpa `members.google_wallet_saved_at`; `/member` então mostra "✓ Na sua Carteira do Google". O endereço fica na classe do passe (`callbackOptions`), gravado por `POST /internal/google-wallet/setup`.

Código: `Integrations/GoogleWallet/GoogleWallet.cs` (opções, assinatura, API REST), `Integrations/GoogleWallet/GoogleWalletCallbacks.cs` (verificação dos avisos), `Features/MemberArea/MemberWallet.cs` (conteúdo do passe), `ReceiveGoogleWalletCallback.cs` e `SetupGoogleWallet.cs`. Testes: `MemberWalletTests.cs` e `GoogleWalletCallbackTests.cs` (o `ApiFactory` usa chaves de teste e fakes da API e das chaves do Google).

## Configuração (uma vez)

1. **Conta de emissor**: no [Google Pay & Wallet Console](https://pay.google.com/business/console), crie a conta de emissor da Google Wallet API com o nome público "Galo Irlanda" e anote o **Issuer ID**.
2. **Google Cloud**: crie um projeto, ative a **Google Wallet API** e crie uma **conta de serviço**. Gere uma chave **JSON** para ela (guarde fora do repositório).
3. **Autorize a conta de serviço**: no Wallet Console, em *Users*, convide o e-mail da conta de serviço (`...@...iam.gserviceaccount.com`) como **Developer**.
4. **Configure a API** com o JSON da chave (`client_email` e `private_key`):
   - Local: `dotnet user-secrets set "GoogleWallet:IssuerId" "338800..." --project apps/api/src/GaloIrlanda.Api` (idem `GoogleWallet:ServiceAccountEmail` e `GoogleWallet:PrivateKey`; a chave pode ir com os `\n` escapados, como está no JSON).
   - Produção: `GoogleWallet__IssuerId`, `GoogleWallet__ServiceAccountEmail`, `GoogleWallet__PrivateKey` em `apps/api/.env.production` → `fly secrets set`.
5. **Logo**: o Google baixa a imagem do passe, então ela precisa estar em HTTPS público. Padrão: `{Site:PublicUrl}/logo-512.png`. Em desenvolvimento (`localhost`), aponte `GoogleWallet:LogoUrl` para uma URL pública da logo.
6. **Avisos de salvar/remover**: `GoogleWallet__CallbackUrl` (já no `fly.toml`) e, depois do deploy, uma vez:
   ```powershell
   $secret = (Get-Content apps/api/.env.production | Where-Object { $_ -like 'Internal__Secret=*' }) -replace '^Internal__Secret=', ''
   Invoke-RestMethod -Method Post https://api.galoirlanda.com/internal/google-wallet/setup -Headers @{ 'X-Internal-Secret' = $secret }
   ```
   A resposta traz `classId` e `callbackUrl`. Em desenvolvimento não há avisos (o Google não alcança `localhost`).

## Modo demo e publicação

- Conta nova começa em **modo demo**: só contas com papel Admin/Developer no emissor ou cadastradas como **contas de teste** conseguem salvar o passe, e o título aparece com "[TEST ONLY]".
- Para liberar para todos os sócios: complete o **Business Profile**, tenha a classe criada (o primeiro "Adicionar" já cria) e screenshots do passe, e peça **publishing access** no console. O Google revisa.
- As diretrizes de marca do Google recomendam o botão oficial "Adicionar ao Google Wallet"; vale trocar o botão de texto pelo oficial antes da revisão.

## Testando localmente

- Faça login em `/member` com um sócio e clique no botão **no computador** (o celular não abre `localhost`). Salve com a conta Google que é Admin/Developer do emissor; o passe aparece no app (Android) ou em wallet.google.com.
- Sincronização: mude o nome em `/account`, reemita em `/admin/members` ou cancele **na hora** (`stripe subscriptions cancel sub_...`; cancelar "no fim do período" mantém "Em dia" até lá).
- `PATCH ... 404` no log da API = aquele sócio não salvou o passe. Confira se a assinatura cancelada é a do mesmo sócio (`subscriptions.stripe_subscription_id`): cada Checkout cria um customer novo no Stripe, mesmo com o mesmo e-mail.
