# Stripe — planos de sócio

Decisões: [ADR 0008](../adr/0008-pagamentos-stripe.md) (Stripe é a fonte da verdade) e [ADR 0025](../adr/0025-planos-de-socio-e-kit.md) (planos e kit).

## Como funciona

- `GET /api/public/membership/plans` lê os preços configurados no Stripe e devolve as tarifas à venda.
- `POST /api/public/membership/checkout` recebe a tarifa e abre um Checkout em `mode=subscription` com o preço recorrente e, nas tarifas com kit, o preço de cobrança única (entra só na primeira fatura).
- O webhook cria o sócio, guarda o intervalo da assinatura e, com o pagamento confirmado, o pedido do kit.
- **Idioma** ([ADR 0031](../adr/0031-site-em-portugues-e-ingles.md)): Checkout e portal abrem no idioma da tela (`locale` `pt-BR` ou `en`), com os endereços de volta em `/en` quando em inglês; o idioma vai nos metadados (`locale`) e passa para a conta. A API não traduz o nome dos produtos: ele aparece como foi cadastrado no Stripe.

Código: `Integrations/Stripe/StripeGateway.cs`, `Features/Membership/` (`PlanCatalog`, `ListMembershipPlans`, `StartCheckout`, `StripeWebhook`, `ProvisionMember`) e `Features/Kits/`.

## Produtos e preços

Todos em **EUR**. O nome do produto aparece no Checkout e no recibo. Como o Stripe guarda um nome só por produto, os nomes são **bilíngues** (ex.: "Sócio Galo Irlanda · Membership", "Kit de boas-vindas · Welcome kit"), tanto no modo de teste quanto no ativo; a descrição, se houver, também.

| Produto | Preço | Tipo | Configuração |
|---|---|---|---|
| Sócio Galo Irlanda | €5,00 | recorrente, a cada 1 mês | `Stripe__Prices__Monthly` |
| Sócio Galo Irlanda | €54,00 | recorrente, a cada 1 ano | `Stripe__Prices__Yearly` |
| Kit de boas-vindas | €20,00 | cobrança única | `Stripe__Prices__KitMonthly` |
| Kit de boas-vindas | €16,00 | cobrança única | `Stripe__Prices__KitYearly` |

- O produto "Sócio Galo Irlanda" já existe em produção com um preço mensal. Se ele for de €5, use o mesmo `price_...`; se não for, crie o de €5 (quem já assina continua no antigo).
- Nos preços do kit, dê um apelido (*price description*) para não confundir os dois: "Kit com a mensal" e "Kit com a anual".
- A tarifa só aparece no site se o preço estiver ativo e for do tipo da tabela.

Pela Stripe CLI, no modo de teste:

```bash
stripe products create --name="Sócio Galo Irlanda"      # anote o prod_...
stripe prices create --product=prod_SOCIO --currency=eur --unit-amount=500  -d "recurring[interval]=month"
stripe prices create --product=prod_SOCIO --currency=eur --unit-amount=5400 -d "recurring[interval]=year"
stripe products create --name="Kit de boas-vindas"      # anote o prod_...
stripe prices create --product=prod_KIT --currency=eur --unit-amount=2000 --nickname="Kit com a mensal"
stripe prices create --product=prod_KIT --currency=eur --unit-amount=1600 --nickname="Kit com a anual"
```

## Webhook

Endpoint `https://api.galoirlanda.com/stripe/webhook`, eventos:

- `checkout.session.completed`
- `checkout.session.expired` (loja: devolve o estoque de quem não pagou, ADR 0043)
- `checkout.session.async_payment_succeeded` (**novo**: meio de pagamento que confirma depois)
- `customer.subscription.created`, `customer.subscription.updated`, `customer.subscription.deleted`

## Customer Portal

Em **Settings → Billing → Customer portal**: cancelamento **no fim do período pago**, troca de cartão e recibos. **Não** habilite a troca de plano (mensal ↔ anual) por enquanto.

Se usar *restricted key*, ela precisa ler **Prices**, além do que o checkout, as assinaturas, as faturas e o portal já usam.

## Testar antes de publicar (modo de teste)

1. Crie os produtos e preços acima no modo de teste e configure os segredos locais:
   ```bash
   dotnet user-secrets set "Stripe:SecretKey" "sk_test_..." --project apps/api/src/GaloIrlanda.Api
   dotnet user-secrets set "Stripe:Prices:Monthly" "price_..." --project apps/api/src/GaloIrlanda.Api
   # idem Stripe:Prices:Yearly, Stripe:Prices:KitMonthly e Stripe:Prices:KitYearly
   ```
2. `stripe listen --forward-to localhost:5137/stripe/webhook` e grave o `whsec_...` em `Stripe:WebhookSecret`.
3. Compre cada tarifa com o cartão `4242 4242 4242 4242`. Confira: primeira cobrança de €5, €25, €54 e €70; carteirinha com a tarifa; kit em `/admin/kits`.
4. **Quem volta a ser sócio**: cancele uma assinatura no painel (cancelamento imediato) e abra um novo checkout com o mesmo e-mail. Confira que é o mesmo cliente no Stripe e que a página **não mostra cartão salvo nem dado pessoal** além do e-mail. Se mostrar, não publique o reaproveitamento do cliente.

## Publicar

1. No modo **live**, crie os preços (o modo de teste não passa para o live: os ids são outros).
2. No webhook live, acrescente o evento `checkout.session.async_payment_succeeded`.
3. Faça o merge e espere o deploy (a migration entra sozinha). Até aqui só a mensal é vendida, pelo `Stripe__PriceId` antigo.
4. Preencha os quatro `Stripe__Prices__*` no `apps/api/.env.production` e envie com `fly secrets set` ([`deploy.md`](../deploy.md), "Dia a dia").
5. Em `/admin/settings`, preencha "O que vem no kit" e "Como o kit chega".
6. Faça uma compra real (reembolsável) e confira o sócio, o kit e o recibo.
7. Com tudo certo, `fly secrets unset Stripe__PriceId` e apague a linha do `.env.production`.
