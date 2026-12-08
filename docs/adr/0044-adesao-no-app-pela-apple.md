# 0044. Adesão no app pela compra da Apple, só nos planos sem kit

- Status: Aceito
- Data: 2026-12-08

## Contexto
O [ADR 0042](0042-adesao-no-app-pelo-stripe.md) punha o checkout do Stripe dentro do app, com risco real de recusa: a adesão libera votações, documentos e fotos no app, e a diretriz 3.1.1 exige para isso o sistema de compra da Apple. Preferimos não negociar com a revisão. Substitui o 0042.

## Decisão
- **No app**: só os planos **sem kit** (mensal e anual), como assinatura da Apple (StoreKit 2, biblioteca `expo-iap`, sem serviço de terceiros como RevenueCat).
- **No site**: as quatro tarifas continuam no Stripe, com kit. O app não aponta para lá.
- **Loja**: produto físico continua no Stripe (3.1.3(e), [ADR 0043](0043-loja-de-produtos-proprios.md)).
- A mesma tabela `subscriptions` guarda as duas, com `store` (`stripe` ou `apple`). Para a Apple, a fonte da verdade é ela.
- A API confere sozinha a assinatura (JWS) das transações e dos avisos até a raiz "Apple Root CA - G3", sem chave nossa. A situação sai das datas da transação. A compra leva o id da conta (`appAccountToken`).
- Exclusão de conta com assinatura da Apple **avisa** e não impede: só a pessoa cancela. Uma conta nova pode restaurar a compra de uma conta excluída.
- Compras *Sandbox* (TestFlight e revisão) são aceitas em produção (`AppStore__AllowSandbox`).

## Consequências
- A Apple fica com 15% (Small Business Program) ou 30%, decide os reembolsos e é quem emite os recibos.
- Dois sistemas de cobrança para acompanhar. Quem é sócio por um não consegue assinar pelo outro.
- O período de tolerância (*Billing Grace Period*) fica desligado no App Store Connect; se um aviso se perder, o cron encerra a assinatura 3 dias depois do fim do período.
- Não há desconto de indicação nem kit na compra pelo app.
