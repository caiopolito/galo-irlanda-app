# 0019. Google Wallet: avisos de salvar e remover o passe

- Status: Aceito
- Data: 2026-12-02

## Contexto
Com o Google Wallet em produção ([ADR 0017](0017-google-wallet-passe-sincronizado.md)), a área do sócio continuava mostrando "Adicionar ao Google Wallet" para quem já tinha salvo o passe. O 0017 decidiu não guardar se o sócio salvou (o 404 do `PATCH` bastava para a sincronização). Havia duas formas de saber: consultar o objeto no Google a cada carregamento da carteirinha (campo `hasUsers`, sem garantia de voltar a `false` quando o passe é removido) ou receber os avisos que o Google manda quando um passe é salvo (`save`) ou removido (`del`).

## Decisão
- **Avisos do Google** (callbacks por classe): a classe do passe ganha `callbackOptions.url` = `https://api.galoirlanda.com/google-wallet/callback` (config `GoogleWallet__CallbackUrl`), gravado com `POST /internal/google-wallet/setup` e incluído no JWT de "Adicionar" para ambientes novos.
- **Coluna `members.google_wallet_saved_at`**: `save` grava a data (um `save` repetido mantém a primeira); `del` volta para `null`. Revê o ponto "sem tabela nova" do 0017.
- **Assinatura verificada na API**, no formato ECv2SigningOnly do Google: chave intermediária assinada por uma chave raiz ainda válida (buscadas em `https://pay.google.com/gp/m/issuer/keys`, cache de 6 h), intermediária dentro da validade, mensagem assinada pela intermediária para o nosso emissor (`GooglePayPasses` → Issuer ID), mensagem dentro da validade e da nossa classe. Implementado com `System.Security.Cryptography`, porque o Tink (recomendado pelo Google) não tem versão oficial para .NET.
- O endpoint fica fora de `/api` (como o webhook do Stripe): o Google não manda o header anti-CSRF; a autenticidade vem da assinatura. Aviso inválido → 400; passe desconhecido → 200 e ignora.
- A sincronização do passe (0017) continua igual: o `PATCH` não depende da coluna, para não parar de atualizar se um aviso se perder.

## Consequências
- `/socio` mostra "✓ Na sua Carteira do Google" para quem salvou; o botão continua abrindo o passe.
- Os avisos são "melhor esforço": um aviso perdido deixa o estado errado até o próximo `save`/`del` daquele sócio.
- Passes salvos antes desta mudança só aparecem como salvos depois de um novo `save` (remover e adicionar de novo).
- Dá para saber quantos sócios usam o Wallet (`count(*) where google_wallet_saved_at is not null`).
- Apple Wallet terá o mecanismo dele (registro de dispositivos no web service do passe) quando for implementado.
