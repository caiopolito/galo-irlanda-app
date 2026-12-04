# 0027. Grupo do WhatsApp só para quem tem conta

- Status: Aceito
- Data: 2026-12-04

## Contexto
O link de convite do grupo aparece no cabeçalho, no rodapé e na resposta de `GET /api/public/landing`: qualquer pessoa ou robô pode copiá-lo. Com contas gratuitas ([ADR 0026](0026-contas-sem-pagamento.md)), há como pedir cadastro sem cobrar.

## Decisão
- A API pública **deixa de enviar o link**. O campo continua no contrato, sempre vazio, por uma versão (expandir → contrair).
- Quem está logado recebe o link em `GET /api/conta/whatsapp`.
- "Entrar no grupo" para visitante leva ao cadastro e, confirmada a conta, de volta ao grupo.
- O link continua editado em `/admin/configuracoes`.
- Depois de publicar, **redefinir o link de convite no WhatsApp** (o atual já circulou) e salvar o novo no admin. Recomenda-se ligar a aprovação de novos membros no grupo.

## Consequências
- Robôs e curiosos deixam de achar o link no site.
- Não é controle de acesso forte: quem tem conta pode repassar o link, e conta gratuita só exige um e-mail válido. A moderação do grupo continua sendo no WhatsApp.
- Entrar no grupo passa a ter um passo a mais.
