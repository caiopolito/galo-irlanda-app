# Revisão das diretrizes da App Store

Feita em 2026-12-07 sobre as [App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/) atualizadas em 2026-10-16. Cobre o que o app faz hoje e o que está planejado (loja e adesão). Não cobre os termos alternativos da UE (DMA), que são outro contrato. Refazer antes de enviar.

## Falta resolver antes de enviar

| Diretriz | O que pede | Situação |
|---|---|---|
| 5.1.1(i) | Link para a política de privacidade **dentro do app** e no App Store Connect | Feito: na aba Mais, no início e na tela de entrada. Falta preencher no App Store Connect |
| 1.5 | Um jeito fácil de falar com a gente, no app e no Support URL; passe da Wallet com contato do emissor | Feito: tela "Fale com a gente" (e-mail e Instagram das Configurações do admin). Falta o Support URL e conferir o passe |
| 2.1(a) | Conta de demonstração que funcione, back-end ligado, nada de texto provisório | A entrada por código vai para uma caixa que o revisor não lê. Decidido fazer uma conta de revisão (de sócio) com código fixo, só para um endereço configurado e descrita nas notas de revisão. Tirar placeholders (`[Adversário]` etc.) do conteúdo de produção |
| 2.3 | Descrição, capturas, privacidade e classificação etária fiéis | Fazer na Fase 4 |
| 5.1.1 / 5.1.2 | Rótulos de privacidade; a política diz o que é coletado, com quem é dividido, por quanto tempo e como excluir | Revisar `/privacy` para o app, o Stripe e os endereços de entrega da loja |

## Atendido

| Diretriz | Como |
|---|---|
| 4.8 (entrada social) | Google e também Apple |
| 5.1.1(v) (excluir conta) | Exclusão no app, com a revogação do Sign in with Apple ([ADR 0041](../adr/0041-revogar-o-sign-in-with-apple-na-exclusao.md)); falta testar contra a Apple de verdade |
| 4.2 (mais que um site) | Telas nativas, carteirinha offline, Wallet |
| 3.1.1 / 3.1.3 | Hoje o app não vende nada |

## Regras para a loja e a adesão

| Diretriz | O que fica obrigatório |
|---|---|
| 3.1.3(e) | Produto físico **tem** que ser pago fora do sistema da Apple (Stripe, Apple Pay). A loja está dentro |
| 5.1.1(v) | Ver a loja **sem login**; pedir conta só na hora de comprar |
| 4.9 | Apple Pay com a marca certa e tudo informado antes de pagar. Na adesão (recorrente): duração e renovação até cancelar, o que se recebe, quanto se cobra e como cancelar |
| 2.3.1(a), 2.5.19 | Nada escondido: descrever a loja e a adesão nas notas de revisão; **não** ligar a compra por chave remota depois da aprovação |

## Riscos que não dá para eliminar

- **Adesão paga pelo Stripe** (3.1.1 × 3.1.3(e)). A 3.1.1 exige o sistema da Apple para assinatura que libera funções no app. Kit e benefícios em pubs são do mundo real; votações, documentos e fotos são funções do app. O texto não trata do pacote misto: a revisão pode recusar. Plano B: enviar uma versão sem a adesão (a loja continua).
- **Conteúdo de terceiros** (5.2.1 e 5.2.2). Os jogos vêm de uma API não documentada da ESPN, e a Apple pode pedir autorização. O escudo do Atlético não deve aparecer no app, no ícone nem nas capturas (ADR 0033).
