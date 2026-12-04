# 0032. Verificação da carteirinha em inglês e votações com texto em inglês

- Status: Aceito
- Data: 2026-12-04

## Contexto
Complementa o [ADR 0031](0031-site-em-portugues-e-ingles.md). Quem lê o QR da carteirinha é o pub parceiro, na Irlanda, não o sócio. E as votações têm texto digitado no admin (como a anotação à mão) que ficou de fora da lista de campos com versão em inglês.

## Decisão
- A página de verificação é **sempre em inglês**: o QR aponta para `/en/card/{token}` e o endereço sem `/en` (QR já impresso, PDF antigo) redireciona.
- Os campos opcionais em inglês (entrega 5 do ADR 0031) incluem as **votações**: título, descrição, opções e anotação à mão. Vazio, vale o português.

## Consequências
- Passe do Google Wallet já salvo troca de QR na próxima sincronização; até lá o redirecionamento resolve.
- A entrega 5 mexe também em `polls` e `poll_options`.
