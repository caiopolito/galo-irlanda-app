# 0025. Planos de sócio e kit de boas-vindas

- Status: Aceito
- Data: 2026-12-03

## Contexto
Havia uma tarifa só, mensal, configurada em `Stripe__PriceId`, e o valor mostrado no site era digitado no `/admin`. A torcida passa a vender quatro tarifas (mensal e anual, com ou sem um kit de boas-vindas entregue em mãos), e no futuro pode vender o kit avulso. Complementa o [ADR 0008](0008-pagamentos-stripe.md), que continua valendo.

## Decisão
- **Quatro tarifas** (`monthly`, `monthly_kit`, `yearly`, `yearly_kit`), escolhidas em `/seja-socio` antes dos dados. O checkout é uma assinatura; o kit é um preço de cobrança única na mesma sessão, cobrado só na primeira fatura.
- **Preços no Stripe**: um id por preço (`Stripe__Prices__Monthly|Yearly|KitMonthly|KitYearly`). A API lê os valores do Stripe (cache de 5 min) e os serve em `GET /api/public/membership/plans`; o site não guarda preço. Tarifa sem preço configurado, inativo ou do tipo errado não é vendida. `Stripe__PriceId` continua valendo como mensalidade enquanto `Prices__Monthly` estiver vazio.
- **Assinatura**: o espelho ganha `billing_interval` (`month`/`year`), lido do preço no Stripe. A tarifa escolhida não é guardada no sócio.
- **Kit**: tabela própria `kit_orders`, sem vínculo com a assinatura, um pedido por sessão de checkout paga. O admin marca a entrega em `/admin/kits`; a mudança entra no histórico.
- **Sem assinatura em duplicidade**: quem tem assinatura `past_due`, `unpaid` ou `paused` regulariza no portal em vez de abrir outra. Quem volta a ser sócio reaproveita o cliente do Stripe.

## Consequências
- Mudar um preço é criar outro `price` no Stripe e trocar o segredo; quem já assina continua no preço antigo.
- A página inicial e `/seja-socio` dependem de uma leitura no Stripe. Se falhar, a home usa o valor das configurações e a tela de tarifas oferece tentar de novo.
- O checkout é anônimo: quem digitar o e-mail de um ex-sócio abre uma sessão no cliente dele. Conferir no modo de teste que nada salvo aparece ali (ver [`integracoes/stripe.md`](../integracoes/stripe.md)).
- Vender o kit avulso exige só um checkout de pagamento único que grave em `kit_orders` (hoje o pedido pressupõe um sócio na lista do admin).
- Reembolso de kit não é tratado: o pedido continua na lista.
