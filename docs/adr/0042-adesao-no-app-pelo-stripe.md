# 0042. Adesão no app, paga pelo Stripe

- Status: Substituído por [0044](0044-adesao-no-app-pela-apple.md)
- Data: 2026-12-07

## Contexto
O [ADR 0036](0036-sem-compra-dentro-do-app.md) deixou a primeira versão do app sem vender nada. Queremos que dê para virar sócio pelo app antes do lançamento. A [revisão das diretrizes](../mobile/revisao-diretrizes-apple.md) mostra que a adesão mistura o mundo real (kit, benefícios, encontros) com funções do app. Substitui o 0036.

## Decisão
- A adesão no app usa o **mesmo checkout do Stripe** do site, aberto na folha de navegador do sistema; o Apple Pay aparece na página do Stripe. Sem compra pelo sistema da Apple.
- O Stripe continua a única fonte do status de sócio ([ADR 0008](0008-pagamentos-stripe.md)): o app não libera nada sozinho, espera o webhook.
- Só com conta (Apple, Google ou código por e-mail). Antes de pagar, a tela diz o que a 4.9 pede.
- Apresentamos como associação a uma torcida do mundo real, e dizemos isso nas notas de revisão.
- Se a Apple recusar, a versão enviada em seguida sai **sem** a adesão, sem chave escondida para religar.

## Consequências
- Sem comissão da Apple e sem segundo sistema de cobrança.
- Risco real de recusa e de atraso no lançamento.
- O checkout precisa voltar para o app (endereços de sucesso e cancelamento próprios).
