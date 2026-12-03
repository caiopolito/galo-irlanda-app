# Planos de sócio — especificação para implementação

Status: **implementado** (dez/2026), aguardando os preços no Stripe. Ver [ADR 0025](adr/0025-planos-de-socio-e-kit.md) e [`integracoes/stripe.md`](integracoes/stripe.md).

Onde a implementação difere da sugestão abaixo: os códigos na API são `monthly`, `monthly_kit`, `yearly`, `yearly_kit` (as letras ficam só na tela); o intervalo fica na assinatura (`subscriptions.billing_interval`), não no sócio; o kit tem tabela própria (`kit_orders`), pensando em venda avulsa.

Antes existia uma única tarifa (mensal, `Stripe__PriceId`). Esta feature troca o "Seja sócio" por uma
escolha entre quatro tarifas, seguida dos dados do sócio e do Checkout do Stripe.

## Telas de referência

Canvas de design (privado): https://claude.ai/artifact/XxkBt9FRGDkqybgU3MtgTt — "Galo Irlanda · Planos de sócio".
Cópia do HTML em [`docs/layout/`](layout/):

| Arquivo | Tela |
|---|---|
| `Planos.dc.html` | 1. Escolha a tarifa — desktop (1440) |
| `Planos-Checkout.dc.html` | 2. Seus dados — desktop (1440) |
| `Planos-m.dc.html` | 1. Escolha a tarifa — mobile (390 px) |
| `Planos-Checkout-m.dc.html` | 2. Seus dados — mobile (390 px) |

Fluxo: **escolha a tarifa → seus dados → Stripe Checkout**. Mesma linguagem visual de
`Landing-A`/`Landing-A1` (painel de embarque; tarifas como "classes" de passagem).

Os `.dc.html` usam placeholders de preço. Substituir conforme a tabela abaixo:
`€[valor]` → preço do plano, `€[adesão]` → kit (€20 ou €16), `€[total]` → primeira cobrança,
`[X]%` → 10%.

## Tarifas e preços

| Código | Plano | Recorrente | Cobrança única (1ª fatura) | 1ª cobrança |
|---|---|---|---|---|
| `MEN` | Mensal | €5 / mês | — | €5 |
| `KIT` | Mensal + Kit | €5 / mês | Kit de boas-vindas **€20** | €25 |
| `ANO` | Anual | €54 / ano ("sai por €4,50/mês", 10% off) | — | €54 |
| `A+K` | Anual + Kit | €54 / ano | Kit **€16** (com desconto) | €70 |

- Seleção padrão na tela: `KIT`. Selo "☘ melhor preço" no `ANO`.
- Custo do kit: ~€15, **entregue em mãos** (sem frete). Os €20 do mensal cobrem custo + taxas + folga
  mesmo que o sócio cancele após o 1º mês; no anual o kit sai a preço de custo porque o ano já está pago.
- Renovação do anual: €54 (o kit não se repete).

## Implementação sugerida

**Stripe**
- Dois `price` recorrentes (mensal €5, anual €54) e dois `price` one-time (kit €20, kit €16) no mesmo produto
  ou num produto "Kit de boas-vindas".
- Checkout em `mode=subscription` com o price recorrente + o price one-time em `line_items`:
  o Stripe cobra o item avulso só na primeira fatura.
- Configuração: trocar o `Stripe__PriceId` único por algo como `Stripe__Prices__Monthly`, `__Yearly`,
  `__KitMonthly`, `__KitYearly` (secrets no Fly + `.env.production`, nunca commitados).
- O webhook já trata `checkout.session.completed` / `customer.subscription.*`; a validade da
  carteirinha deve seguir o `current_period_end` da assinatura (mensal ou anual) — conferir que nada
  assume "1 mês".
- Aproveitar para resolver o problema de clientes/assinaturas duplicadas no Stripe ao voltar a ser sócio
  (reusar o `stripe_customer_id` do membro).

**API (vertical slice)**
- Endpoint de checkout recebe o código da tarifa (`MEN|KIT|ANO|A+K`), valida e monta os `line_items`.
- Endpoint público (ou constante no web) com as tarifas e preços para a tela, para não duplicar valores.
- Membro: guardar a tarifa/intervalo atual e, para kits, `kit_purchased_at` + `kit_delivered_at`
  (migration via `dotnet ef`).
- Admin: lista "kits a entregar" (pagos e não entregues) com ação "marcar como entregue".

**Web**
- Rota da escolha de tarifa e do passo "Seus dados" portando os estilos inline dos `.dc.html`.
- Área do sócio / carteirinha: mostrar a tarifa ("Mensal", "Anual") — o passe do Google Wallet já tem
  o módulo "Mensalidade", que deve refletir o plano.

**Docs**
- Novo ADR (próximo número livre) registrando os planos e o kit. Não editar ADRs antigos.
- Atualizar `docs/database/schema.md`, `docs/integracoes/` (Stripe) e o CLAUDE.md quando implementar.

## Fora de escopo (por ora)
- Plano família.
- Envio do kit pelo correio (se surgir, somar frete ao preço do kit).
