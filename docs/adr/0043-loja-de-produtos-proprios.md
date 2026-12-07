# 0043. Loja de produtos próprios, no site e no app

- Status: Aceito
- Data: 2026-12-07

## Contexto
A torcida vai vender ímãs de geladeira, copos de plástico e camisetas próprias (sem o escudo do Atlético). As camisetas são feitas sob encomenda, em lotes. Plano em [plano-loja.md](../loja/plano-loja.md).

## Decisão
- Catálogo **no nosso banco**, editado no `/admin` (produto, variações, preço, desconto de sócio em %, estoque), em dois idiomas. Não usamos os produtos do Stripe como catálogo.
- Pagamento por **Stripe Checkout** de cobrança única (com Apple Pay), igual no site e no app. O pedido só vale quando o webhook confirma.
- **Ver sem login, comprar só com conta.** O desconto de sócio é um percentual **por produto**, calculado na API para quem está com a mensalidade em dia.
- **Retirada** nos encontros ou **correio, só para a Irlanda** no começo, com o frete pago por quem compra.
- Camiseta é vendida em **lote**: pagamento na hora; o admin fecha o lote e manda para o fabricante. Lote que não bate a meta no prazo é prorrogado uma vez; depois, reembolsado.

## Consequências
- Endereço de entrega é dado pessoal novo: entra no "baixar meus dados" e na exclusão, guardando o que a contabilidade exige.
- Venda a distância traz direito de arrependimento, reembolso e possivelmente VAT: as regras precisam estar numa página de condições antes de vender.
