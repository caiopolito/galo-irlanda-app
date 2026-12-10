# Assinatura de sócio pela App Store

O app vende só os planos sem kit ([ADR 0044](../adr/0044-adesao-no-app-pela-apple.md)). O site continua no Stripe.

## Como funciona
1. O app pede à API os produtos e a marca da conta (`GET /api/account/membership/apple`).
2. A pessoa compra pela folha da Apple; o app manda a transação assinada (`POST /api/account/membership/apple`).
3. A Apple avisa renovações, cancelamentos, falhas e reembolsos em `POST /app-store/notifications`.

## No App Store Connect (uma vez)
1. **Business**: aceitar o *Paid Apps Agreement* e cadastrar banco e impostos. Sem isso os produtos não carregam, nem em teste.
2. Entrar no **App Store Small Business Program** (comissão de 15%).
3. No app (`com.galoirlanda.app`), **Subscriptions**: criar um grupo ("Sócio") com os dois produtos. Os ids **não podem mudar depois** e têm que ser exatamente:
   - `com.galoirlanda.app.member.monthly` (1 mês)
   - `com.galoirlanda.app.member.yearly` (1 ano)
4. Em cada produto: preço, nome e descrição em inglês e português, e a captura de tela para a revisão.
5. **App Information → App Store Server Notifications** (versão 2), nos campos de produção **e** sandbox: `https://api.galoirlanda.com/app-store/notifications`.
6. Deixar o **Billing Grace Period** desligado.
7. **Users and Access → Sandbox**: criar um testador (um e-mail que ainda não seja Apple ID).

Nada disso é segredo; os ids ficam em `AppStore__*` no `appsettings.json`.

## Testar no iPhone
- Não funciona no Expo Go: precisa de um build próprio novo (`docs/mobile/rodar-no-iphone.md`).
- No iPhone, em Ajustes → Desenvolvedor → *Sandbox Apple Account*, entrar com o testador. Nada é cobrado e os períodos são acelerados.
- Contra a API local a compra e a restauração funcionam; os avisos da Apple só chegam à produção.

## A conferir na primeira compra de verdade
- Que a API aceita a transação (se recusar, a tela diz que não deu para confirmar).
- Que o aviso de teste do App Store Connect recebe 200 depois do deploy.
