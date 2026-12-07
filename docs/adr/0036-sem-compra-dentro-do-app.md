# 0036. Sem compra dentro do app

- Status: Substituído por [0042](0042-adesao-no-app-pelo-stripe.md)
- Data: 2026-12-04

## Contexto
A mensalidade é paga pelo Stripe, que é a fonte da verdade ([ADR 0008](0008-pagamentos-stripe.md), [ADR 0025](0025-planos-de-socio-e-kit.md)). A diretriz 3.1.1 da App Store exige compra pelo sistema da Apple para assinaturas digitais que liberam conteúdo no app. A adesão é quase toda do mundo real (encontros, kit físico, benefícios em pubs, o que a diretriz 3.1.3(e) permite pagar por fora), mas o app também mostra votações e documentos, e a revisão pode interpretar diferente. A Irlanda está na UE, onde há termos alternativos (DMA) com taxas e exigências próprias. O Google Play tem regras parecidas.

## Decisão
- **A primeira versão do app não vende nada**: sem checkout, sem preços e sem botão ou link "seja sócio". É o app de quem já é sócio ou tem conta.
- Quem entra sem ser sócio vê um estado neutro ("sua conta ainda não é de sócio"), sem chamada para pagar.
- Mensalidade, recibos e portal do Stripe aparecem só como **situação** ("Em dia", próxima cobrança); a gestão continua no site.
- **Revisitar** compra pelo app (sistema da Apple ou link externo pelos termos da UE) num ADR próprio, depois do app aprovado. Qualquer caminho mantém o Stripe ou um espelho dele em `subscriptions` como fonte única do status de sócio.

## Consequências
- O app não ajuda a conseguir sócios novos; a adesão continua pelo site.
- Menos risco de recusa na revisão e nenhuma comissão da Apple.
- Os textos do app precisam ser revisados para não mandar a pessoa pagar por fora.
