# Plano: loja

Status: **Aceito**, ainda não construído ([ADR 0043](../adr/0043-loja-de-produtos-proprios.md)).

## Modelo
- `products` (nome e descrição em pt/en, fotos, tipo: pronta entrega ou lote, ativo) e `product_variants` (ex.: tamanho; preço, estoque). O desconto de sócio (%) fica no produto.
- `product_batches` (camiseta: abre, meta mínima, prazo, situação).
- `orders` e `order_items` (preço cobrado copiado no item; retirada ou correio; endereço; situação: pago, pronto, entregue/enviado, reembolsado). `kit_orders` continua separado.
- Estoque: reservado ao abrir o checkout, devolvido se a sessão expirar.

## Entregas, nesta ordem
1. `feat(api)`: catálogo, pedidos, checkout e webhook.
2. `feat(web)`: `/shop`, meus pedidos, admin de produtos e pedidos, página de condições.
3. `feat(mobile)`: aba da loja (aberta sem login), checkout e meus pedidos.
4. Adesão no app ([ADR 0042](../adr/0042-adesao-no-app-pelo-stripe.md)).
5. Pendências da [revisão das diretrizes](../mobile/revisao-diretrizes-apple.md), TestFlight e envio.

## Decidido (2026-12-07)
- Desconto de sócio: percentual por produto, no admin.
- Lote que não bate a meta no prazo: prorrogar uma vez; depois reembolsar.
- Correio: só Irlanda no começo, valor fixo por pedido.

## A decidir
- O valor do frete (editável no admin).
- VAT, trocas e reembolsos: conferir com um contador antes de abrir.
