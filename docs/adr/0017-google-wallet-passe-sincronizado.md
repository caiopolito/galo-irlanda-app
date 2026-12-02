# 0017. Carteirinha no Google Wallet: passe genérico sincronizado com a mensalidade

- Status: Aceito
- Data: 2026-12-02

## Contexto
O [ADR 0011](0011-carteirinha-wallet.md) pôs o Wallet como extra, com o Google primeiro. O objetivo é o sócio mostrar a carteirinha no pub parceiro sem abrir o site. Na implementação da carteirinha, o QR leva a `/carteirinha/{token}`, com um token do Data Protection que carrega o id do sócio e o `card_key_version` (reemitir invalida o QR antigo; a situação da mensalidade é conferida ao vivo, não fica no token). O PDF é gerado com SkiaSharp, não QuestPDF.

## Decisão
- **Só Google Wallet** por enquanto; Apple Wallet continua pendente (conta paga, Pass Type ID e certificado). No iPhone o botão fica "em breve".
- **Passe genérico** (Generic pass), não loyalty/event ticket: é uma carteirinha de associação, sem pontos nem data de evento. Classe `{IssuerId}.socio-galo-irlanda`; passe `{IssuerId}.socio-{userId}`.
- **Mesmo QR da carteirinha.** O pub continua escaneando e vendo a situação ao vivo; o passe é só a forma de mostrar. Nenhuma regra nova de verificação.
- **Link "Adicionar"** = JWT RS256 assinado pela API com a chave da conta de serviço, com a classe e o passe dentro (`GET /api/socio/card/google-wallet`). O Google cria os dois no primeiro salvamento; não há chamada prévia à API.
- **Sincronizado**: depois de salvar no banco, a API faz `PATCH` do passe quando a mensalidade muda (webhook do Stripe), a carteirinha é reemitida ou o sócio muda de nome. Assinatura encerrada → passe `EXPIRED` ("Encerrada"); pagamento pendente → "Pendente". Sem passe salvo, o Google responde 404 e nada acontece.
- **Nunca bloqueia o fluxo principal**: falha do Google vira log de aviso; o webhook, a reemissão e o perfil seguem normalmente.
- **Sem pacote novo**: JWT e token OAuth (fluxo JWT bearer da conta de serviço) feitos com `System.Security.Cryptography` + `HttpClient`, atrás de `IGoogleWalletApi` para os testes.
- **Sem tabela nova**: não guardamos se o sócio salvou o passe; o 404 do `PATCH` cumpre esse papel.

## Consequências
- Configuração: conta de emissor no Google Pay & Wallet Console, conta de serviço do Google Cloud convidada como Developer, segredos `GoogleWallet__IssuerId`, `GoogleWallet__ServiceAccountEmail`, `GoogleWallet__PrivateKey` (e `GoogleWallet__LogoUrl` só em desenvolvimento). Passo a passo: [`docs/integracoes/google-wallet.md`](../integracoes/google-wallet.md).
- Conta nova fica em **modo demo** ("[TEST ONLY]", só Admin/Developer/contas de teste salvam) até o Google aprovar o *publishing access*.
- Toda mudança em algo que aparece no passe precisa chamar `MemberWallet.SyncAsync` depois do `SaveChangesAsync`.
- Cada evento de assinatura gera uma chamada ao Google, inclusive para sócios sem passe (404). Aceitável no volume da torcida; se crescer, guardar quem salvou (callback do Google).
- O passe mostra dados pessoais (nome e nº de sócio) num serviço do Google, por escolha do próprio sócio ao clicar em "Adicionar".
- Pendências: botão oficial "Adicionar ao Google Wallet" antes da revisão do Google; mostrar "Cancela em dd/mm" quando a assinatura tem cancelamento agendado; Apple Wallet.
