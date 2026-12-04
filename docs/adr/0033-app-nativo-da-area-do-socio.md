# 0033. App nativo para a área do sócio

- Status: Proposto
- Data: 2026-12-04

## Contexto
O `docs/DESIGN.md` manda fazer "site primeiro, como PWA" e evitar um app nativo separado. A área do sócio já funciona no celular, mas o PWA no iOS tem limites que pesam para a torcida: notificação depende de a pessoa instalar o atalho, não há Apple Wallet integrado, a carteirinha não abre sem internet no pub e o app não aparece na App Store. A conta do Apple Developer Program foi aprovada. Plano completo em `docs/mobile/plano-app-nativo.md`.

## Decisão
- **App nativo em React Native com Expo**, primeiro para iOS; Android depois, com o mesmo código.
- **Escopo**: área do sócio e conta (login, carteirinha com QR, próximo embarque e RSVP, meus embarques, votações, benefícios, fotos em que apareço, documentos, perfil, exclusão de conta). **O admin continua só no web.** Conteúdo público no máximo como tela simples de jogos.
- **O site continua sendo o produto principal**: tudo que o app faz também existe no site, exceto o que só o nativo permite (push, Wallet nativo, carteirinha offline).
- **Dois idiomas**, como o site ([ADR 0031](0031-site-em-portugues-e-ingles.md)): português (padrão) e inglês, seguindo `users.locale` e o idioma do aparelho.
- **Mesma API e mesmas regras do produto**: horário sempre em Dublin e Brasília, aviso legal, tom mineiro, não inventar dados.
- **Marca**: ícone e página da loja usam a logo do Galo Irlanda, não o escudo do Atlético (a revisão da Apple pode pedir autorização de uso, ver [ADR 0012](0012-uso-escudo-oficial.md)). O aviso legal aparece no app e na descrição da loja.
- Estrutura do código: [ADR 0034](0034-estrutura-do-app-e-pacotes-compartilhados.md). Sessão: [ADR 0035](0035-sessao-no-app-nativo.md). Pagamento: [ADR 0036](0036-sem-compra-dentro-do-app.md).

## Consequências
- A regra "site primeiro, como PWA" do `docs/DESIGN.md` muda para "site primeiro; app nativo para a área do sócio" quando este ADR for aceito.
- Toda feature da área do sócio passa a ter duas telas (web e app); o planejamento de cada uma responde "vai pro app também?".
- Versões antigas do app ficam instaladas por meses: a API só evolui de forma aditiva (ADR 0034).
- Conta da Apple, certificados e renovações precisam de dono, registrado no `docs/deploy.md`.
