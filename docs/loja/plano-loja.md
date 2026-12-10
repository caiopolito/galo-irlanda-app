# Plano: loja

Status: **Aceito**. API, telas do app e site estão feitos ([ADR 0043](../adr/0043-loja-de-produtos-proprios.md)). Antes de vender, preencher os trechos entre colchetes da página de condições (`/shop/terms`: VAT, prazo de entrega, trocas e reembolsos).

## Modelo
- `products` (nome e descrição em pt/en, fotos, tipo: pronta entrega ou lote, ativo) e `product_variants` (ex.: tamanho; preço, estoque). O desconto de sócio (%) fica no produto.
- `product_batches` (camiseta: abre, meta mínima, prazo, situação).
- `orders` e `order_items` (preço cobrado copiado no item; retirada ou correio; endereço; situação: pago, pronto, entregue/enviado, reembolsado). `kit_orders` continua separado.
- Estoque: reservado ao abrir o checkout, devolvido se a sessão expirar.

## Como a API funciona
- Público: `GET /api/public/shop/products`. Conta: `POST /api/account/shop/checkout` e `GET /api/account/shop/orders`. Admin: `/api/admin/shop/{products,batches,orders,settings}`.
- `POST /api/account/shop/address` preenche o endereço a partir do Eircode ([aws-location.md](../integracoes/aws-location.md)).
- Frete por peso: cada produto tem `weight_grams`, e `shipping_rates` guarda as faixas ("até X g, Y centavos"),
  editáveis no admin. O pedido soma os itens mais 50 g de embalagem e paga a faixa mais leve que o comporta; acima
  da maior, só retirada. Sem faixas, a loja só oferece retirada. O app mostra o valor no fechamento do pedido.
- Situações do pedido: `pending` → `paid` → `fulfilled`; `expired` (não pagou, o estoque volta) e `refunded`.
- Reembolso é feito **no painel do Stripe**; o admin só marca o pedido. Cancelar um lote não reembolsa sozinho.
- No Stripe, o webhook precisa também do evento `checkout.session.expired`. Sem ele, o cron devolve o estoque só depois de 24 h.

## No site
- `/shop` (vitrine, aberta sem login), `/shop/{id}`, `/shop/cart` (sacola e fechamento), `/shop/thanks`, `/shop/orders` e `/shop/terms`.
- "Loja" só entra no cabeçalho quando há produto à venda.
- A sacola fica no navegador (`localStorage`), para sobreviver à ida ao Stripe e à entrada por e-mail.
- No admin: **Loja** (`/admin/products`: produtos, lotes e frete) e **Pedidos** (`/admin/orders`).

## No app
- Barra do sócio: Jogos · Votações · Início (carteirinha) · Loja · Mais (o antigo Perfil entrou em "Mais"). Quem não é sócio abre a loja pela tela inicial.
- Com `client: "native"`, o checkout volta para `galoirlanda://checkout-return`; a tela do pagamento ouve o link e fecha o navegador.
- Vitrine em duas colunas; tocar abre a página do produto (foto, descrição, tamanho numa lista que abre, quantidade).
- "Meus pedidos" fica na aba "Mais"; para quem não é sócio, na tela inicial.
- Barra "Ver sacola" na loja e no produto: na sacola dá para mudar quantidades, tirar itens e fechar o pedido.
- A sacola fica só na memória do aparelho.

## Entregas, nesta ordem
1. `feat(api)`: catálogo, pedidos, checkout e webhook.
2. `feat(web)`: `/shop`, meus pedidos, admin de produtos e pedidos, página de condições.
3. `feat(mobile)`: aba da loja (aberta sem login), checkout e meus pedidos.
4. Adesão no app, pela assinatura da Apple ([ADR 0044](../adr/0044-adesao-no-app-pela-apple.md)).
5. Pendências da [revisão das diretrizes](../mobile/revisao-diretrizes-apple.md), TestFlight e envio.

## Decidido (2026-12-07)
- Desconto de sócio: percentual por produto, no admin.
- Lote que não bate a meta no prazo: prorrogar uma vez; depois reembolsar.
- Correio: só Irlanda no começo. Preço pelo peso do pedido (2026-12-08; antes seria um valor fixo).

## A decidir
- Os valores das faixas de frete: conferir na An Post com os produtos embalados.
- VAT, trocas e reembolsos: conferir com um contador antes de abrir.
