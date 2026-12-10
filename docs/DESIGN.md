# Galo Irlanda — Definições de layout

Documento de referência para continuar o desenvolvimento do site da torcida **Galo Irlanda** (atleticanos na Irlanda) em qualquer máquina.

## Link do layout

- Canvas de design (privado; compartilhar pelo menu *Share*): https://claude.ai/artifact/471n65s17UftnpCGNB5XGc
  - Página **Website · Landing A**: direção escolhida (desktop + mobile).
  - Página **App · Madrugada**: direção "C", guardada como opção para app.
  - Página **Arquivo**: propostas anteriores, só para referência.
- Canvas dos planos de sócio (privado): https://claude.ai/artifact/XxkBt9FRGDkqybgU3MtgTt
- Cópia do HTML das telas escolhidas em [`docs/layout/`](layout/):

| Arquivo | Tela |
|---|---|
| `Landing-A.dc.html` | Landing pública, desktop (responsiva) |
| `Landing-A1.dc.html` | Área do sócio, desktop (responsiva) |
| `Landing-A-m.dc.html` | Landing pública, mobile (390 px) |
| `Landing-A1-m.dc.html` | Área do sócio, mobile (390 px) |
| `Planos.dc.html` / `Planos-m.dc.html` | Escolha da tarifa de sócio (`/join`), desktop / mobile — ver [planos-de-socio.md](planos-de-socio.md) |
| `Planos-Checkout.dc.html` / `Planos-Checkout-m.dc.html` | Dados do sócio antes do Stripe (`/join/details`), desktop / mobile |

> Os `.dc.html` são arquivos do canvas (usam `<x-dc>` e `support.js` do artifact). Servem como referência visual e de marcação — os estilos são inline e podem ser portados direto para componentes React.

## Histórico das decisões

1. **Rodada 1** — 3 direções de app (A "Contra o Vento", B "Fanzine da Massa", C "Madrugada"). C foi a preferida, mas "faltava algo": gente, Irlanda, humor; o verde-limão lembrava fintech.
2. **Rodada 2** — 3 landings (Painel de Embarque, Flash às 3 da Manhã, Quadro de Giz). Escolhida: **Painel de Embarque**.
3. **Rodada 3** — Painel refeito para soar menos "feito por IA": fontes trocadas, botões em pílula, cantos arredondados, anotações à mão. Criada a **A1 · Área do sócio**.
4. **Rodada 4** — versões mobile da landing e da área do sócio.
5. **Rodada 5** — verde-trevo como segunda cor (variação B do agente de design), com o trevo no fim do sublinhado à mão e o painel em "feltro de sinuca".

## Conceito: "Painel de Embarque"

Cada jogo é um "voo" de volta pra BH. O site usa a linguagem de aeroporto (painel de partidas, portão, cartão de embarque, bagagem, escalas) com calor humano: fotos reais, texto mineiro e anotações escritas à mão.

## Identidade visual

### Cores

Fonte única: `packages/tokens/src/tokens.ts`, que gera o `tokens.css` do site e serve ao futuro app ([ADR 0034](adr/0034-estrutura-do-app-e-pacotes-compartilhados.md)).

| Token | Hex | Uso |
|---|---|---|
| `bg` | `#121110` | Fundo (preto quente, não preto puro) |
| `bg-deep` | `#0B0B0A` | Painel de partidas, seção de fotos |
| `surface` | `#1C1B19` | Cards |
| `line` | `#2A2826` / `#3D3A35` | Bordas e divisores |
| `text` | `#F4F1EA` | Texto principal (off-white) e fundos claros ("papel") |
| `text-soft` | `#D3CEC4` | Parágrafos |
| `muted` | `#A8A398` | Legendas, labels |
| `amber` | `#F5A524` | Destaque de **ação e tempo**: horários, CTA, "Embarcando", anotações à mão |
| `green` | `#3A9D68` | Verde-trevo: **Irlanda e pertencimento** (trevo, "Confirmado", "Em dia", selo DUB ⇄ CNF). 5,57:1 sobre o fundo |
| `green-deep` | `#1E5C3C` | Verde sobre papel: "DUB" e selo "Sócio ativo" na carteirinha (7,02:1) |
| `green-wash` | `#17241C` | Só fundo: o "feltro de sinuca" do painel de partidas |
| `tricolor` | verde / papel / âmbar | Faixa fina no topo da carteirinha e no rodapé (o âmbar faz o papel do laranja) |
| `ink-muted` | `#6B665C` | Labels sobre fundo claro |

### Tipografia (Google Fonts)

- **Young Serif** — títulos e números grandes.
- **Figtree** (400–800) — texto e interface; `font-variant-numeric: tabular-nums` em horários.
- **Reenie Beanie** — anotações à mão, **no máximo 1 por seção** (ex.: "nem às 2 da manhã em Dublin.").

### Componentes

- **Botões**: pílula (`border-radius: 999px`), altura mínima 48–52 px. Primário âmbar com texto escuro; secundário com contorno; terciário como link sublinhado.
- **Cards**: `border-radius` 20–26 px.
- **Plaquinha do painel** (split-flap): `background: linear-gradient(#262421 0 49%, #0B0B0A 49% 51%, #1F1D1B 51%); border-radius: 8px;`
- **Status**: pílulas — âmbar cheio ("Embarcando"), contorno claro ("Confirmado"), contorno apagado ("14 de 20 vagas"), tracejado ("Em votação").
- **Toques humanos**: fotos/cartões levemente rotacionados (±1,5–3°), selo redondo "DUB ⇄ CNF · 9.000 km de saudade", cartão de embarque com picote tracejado.
- **Logo**: a logo oficial da torcida (galo com o pint de Guinness sobre o escudo tricolor, faixa "GALO ☘ Irlanda"), recortada em círculo como no Instagram (`components/ui/Logo.tsx`). Também é o favicon e o ícone do app.
- **Placeholders de foto**: listras diagonais `repeating-linear-gradient(135deg, #24221F 0 14px, #1E1C1A 14px 28px)` com legenda do que deve ir ali.

### Layout responsivo

- Container `max-width: 1240px`, padding lateral `clamp(16px, 4vw, 56px)`.
- Tamanhos com `clamp()`, grids `repeat(auto-fit, minmax(...))`, `flex-wrap`.
- **Mobile (≤ 480 px)**: painel de partidas vira cartões empilhados; cidades e benefícios viram carrossel horizontal; linha do tempo vertical; área do sócio ganha barra de navegação fixa embaixo (Carteirinha · Jogos · Votações · Perfil). No app: Jogos · Votações · **Início** (a carteirinha, no meio, com a logo da torcida) · Loja · Mais.

### Retorno de ações (regra: quem clicou sabe o que está acontecendo)

| Situação | O que aparece | Componente |
|---|---|---|
| Troca de página, primeira carga ou ação enviada (acima de 150 ms) | Faixa âmbar animada no topo | `ProgressBar` (global) |
| Botão trabalhando | Rodinha, botão travado; texto ("Excluindo…") quando ajuda | `AdminButton busy busyLabel`, `BusyLabel` |
| Ação deu certo ou falhou | Aviso flutuante no rodapé (sucesso 4 s, erro 8 s; no celular, acima da barra fixa) | `Toaster` |
| Conteúdo chegando | Esqueleto no lugar; nunca mostrar "nada por aqui" antes da resposta | `Skeleton`, `SkeletonRows` |
| Tela inteira carregando | Rodinha; depois de 4 s, "A API tá acordando…" | `PageLoader` |
| Falha ao carregar | Mensagem com "Tentar de novo" | `LoadError` |
| Troca de página numa lista | A lista anterior fica esmaecida até a nova chegar | `keepPreviousData` + `aria-busy` |
| Presença (RSVP) | A escolha já aparece marcada enquanto grava; volta se der erro | `Trips.tsx` |

Os componentes ficam em `components/feedback/`. Erro e sucesso usam os tokens `--color-danger*` e
`--color-success*` de `tokens.css` (gerado de `packages/tokens/src/tokens.ts`). Com `prefers-reduced-motion`, as animações param; texto e
estado continuam.

## Idiomas

Português (padrão) e inglês em `/en` ([ADR 0031](adr/0031-site-em-portugues-e-ingles.md)). Idiomas **Português (Brasil)** e **English**: visitante tem a lista **PT ▾** no cabeçalho (no celular, dentro do menu); quem está logado escolhe dentro do menu da conta; navegador sem português recebe uma sugestão, sem redirecionamento. O inglês é escrito para manter o humor: sócio → *member*; "A Massa" e "Galo" não se traduzem. Abaixo de 1100 px o botão "Entrar no grupo" sai do cabeçalho (o convite segue no rodapé).

Quem tem conta leva o idioma para fora do site: e-mails, Checkout e portal do Stripe e o passe do Google Wallet usam o idioma guardado na conta (gravado no cadastro, na adesão, na primeira entrada ou na troca pelo menu); o PDF da carteirinha sai no idioma da tela. A página que o pub abre pelo QR é sempre em inglês ([ADR 0032](adr/0032-verificacao-em-ingles-e-votacoes-bilingues.md)). O admin também é bilíngue. Eventos (título, local sem cadastro, volta pra casa), cidades, marcos, kit, benefícios e votações têm, no admin, um bloco **Em inglês (opcional)**; em branco, o site em inglês mostra o português. Notícias, fotos, locais e documentos têm um idioma só.

## Estrutura das páginas

Endereços em inglês ([ADR 0030](adr/0030-rotas-e-nomes-em-ingles.md)); os antigos, em português, redirecionam.

### Landing pública (A)

1. Header — logo da torcida + "Galo ☘ Irlanda", nav (Jogos, Pubs, Da Torcida, Fotos), menu da conta, CTA "Entrar no grupo".
2. Hero — "O Galo nunca joga sozinho." + "nem às 2 da manhã em Dublin." + foto + cartão "Próximo embarque".
3. Painel de partidas — relógios BH/Dublin + tabela de jogos e encontros.
4. Portão 01 — próximo jogo (data, horário duplo, pub, volta pra casa) + "Tô dentro" / "Pôr na agenda".
5. Três portões — Dublin (DUB), Cork (ORK), Galway (GWY).
6. Da Torcida — notícias.
7. Bagagem de mão — mural de fotos.
8. Escalas — 1908, 1950, 1971, 2013, 2021.
9. Seja sócio — cartão de embarque + CTA para a área do sócio.
10. Footer — "Eu acredito. Em qualquer fuso." + aviso legal.

### Menu da conta (todas as telas)

O cabeçalho do site, o da área do sócio e o das telas sem acesso usam a mesma marca (`Brand`: logo + "Galo ☘ Irlanda", leva à página inicial).

Um componente só (`AccountMenu`) no cabeçalho do site, na área do sócio e no admin:

- **Visitante**: "Entrar" (no celular, o ícone de pessoa).
- **Logado**: círculo com a inicial que abre o menu: nome e e-mail, "Área do sócio" (sócios), "Meu perfil", "Seja sócio" (quem não é), "Painel admin" (editor/admin) e "Sair". Fecha com Esc, clique fora ou troca de página.
- Enquanto a sessão não é conhecida (inclusive no SSR), um espaço do mesmo tamanho: nada pula.

O cabeçalho do site fica fixo no topo. Os links de seção apontam para `/#secao` (funcionam de qualquer página), seguem a ordem da página (Jogos, Pubs, Da Torcida, Fotos) e a seção à vista fica marcada pela rolagem; "Da Torcida" e "Fotos" continuam na página mesmo vazias. Na área do sócio, o cabeçalho fica fixo no topo (desktop; no celular há a barra de baixo) e a marcação acompanha a rolagem: no topo, "Painel"; depois cada seção na ordem da página (o menu segue a mesma ordem), inclusive as lado a lado e as do fim; a clicada fica marcada até a pessoa rolar.

### Entrar, criar conta e grupo

- `/sign-in`: link por e-mail; leva a `/sign-up`. Depois de entrar a pessoa volta para onde estava; sem destino, sócio vai para `/member` e os demais para `/account`.
- `/sign-up`: nome, e-mail, telefone (obrigatório), cidade (opcional, Dublin marcada), novidades (desmarcado), Turnstile. A conta só nasce no link do e-mail (`/sign-up/confirm`).
- "Entrar no grupo" (cabeçalho) e "WhatsApp" (rodapé) levam a `/group`: visitante cai no cadastro e volta; quem tem conta vê o botão com o convite.
- `/join/details`: visitante preenche tudo (e passa pelo Turnstile); logado vê com qual conta assina e só os campos que faltam.

### Sua conta e privacidade

- `/account` (qualquer pessoa logada; `/account` redireciona para cá): situação de sócio, dados (como chamar, nome completo, telefone obrigatório com código do país numa lista (bandeira emoji e código) e número só com dígitos, cidade opcional, novidades por e-mail; marcação em fotos para sócios), sessão e **excluir conta** (avisos, caixa desmarcada "manter meu nome e e-mail para novidades", e-mail digitado como confirmação).
- `/privacy` (link no rodapé e na adesão): o que guardamos e os direitos; contato `privacy@galoirlanda.com`.
- `/unsubscribe?token=…`: sai das novidades sem login, com um botão.
- Admin → Usuários: todas as contas, com telefone e quem aceita novidades; exporta a lista em CSV.

### Seja sócio (planos)

Etapas: **Tarifa → Seus dados → Pagamento** (no Stripe).

1. `/join` — "Escolha sua tarifa.": quatro tarifas como bilhetes (plaquinhas MEN, KIT, ANO, A+K; Mensal + Kit marcada de saída; selo "☘ melhor preço" na Anual), resumo com "Continuar" (fixo embaixo no celular), tabela comparativa (só em telas largas) e perguntas rápidas.
2. `/join/details` — "Quem vai embarcar?": formulário e o resumo da tarifa em cartão de embarque sobre papel (no celular, o cartão vem antes).

Preços vêm do Stripe; itens e entrega do kit, de `/admin/settings`. Sem eles, os placeholders `€[valor]` e `[...]`.

### Loja

Aberta sem login; conta só na hora de pagar ([plano](loja/plano-loja.md)). O link "Loja" aparece no cabeçalho só quando há produto à venda.

- `/shop`: vitrine em grade; `/shop/{id}`: foto, preço (e o de sócio, em verde), tamanho (nada vem marcado) e quantidade; lote mostra o prazo (Dublin e Brasília) e quanto falta para a meta.
- `/shop/cart`: sacola, retirada ou correio (Eircode preenche o endereço), total e pagamento no Stripe.
- `/shop/orders` (logado) e `/shop/terms` (condições).

### Área do sócio (A1)

Saudação ("Bom dia, [Nome]." / "ou boa madrugada, né") · carteirinha em formato de cartão de embarque com QR + Google Wallet/Apple Wallet/PDF · próximo embarque com RSVP (Vou / Talvez / Não vou) · meus embarques · mensalidade e recibos · votação da torcida · benefícios · fotos em que o sócio aparece · documentos (estatuto, ata, regras) · indicar amigo.

## Premissas (regras do projeto)

- **Nunca usar azul** — remete ao Cruzeiro. Preto, off-white e âmbar. Única exceção: a arte oficial do Google e da Apple, usada sem editar, nos botões das carteiras (`apps/web/src/assets/wallet`) e no "G" do botão de entrada (`apps/web/src/assets/sign-in`).
- **Escudo oficial**: pode ser usado no layout ([ADR 0012](adr/0012-uso-escudo-oficial.md)), sempre num único componente. A marca da torcida é a logo oficial do Galo Irlanda (substituiu o monograma "GI"); o escudo do Atlético aparece no próximo jogo e na carteirinha.
- **Verde-trevo é a cor da Irlanda e de quem é da casa** (trevo de 3 folhas, DUB, confirmado, sócio). O âmbar continua mandando em tudo que é hora e ação. Nada de verde em botão, em horário, em bloco grande saturado ou em tom de fintech. Trevo desenhado à mão (`components/ui/Clover.tsx`), de 3 folhas; o de 4 folhas só como piada pontual.
- **Horário sempre duplo**: Dublin + Brasília, guardado em UTC e convertido por fuso, nunca por diferença fixa ([ADR 0009](adr/0009-fuso-horario-utc.md)).
- **Não inventar dados**: usar placeholders `[Adversário]`, `[Pub parceiro]`, `€[valor]`, `[X]%`, `[dd/mm]` até ter informação real. Confirmar fatos históricos (ex.: "1950 – Campeões do Gelo") em fonte oficial antes de publicar.
- **Aviso legal no rodapé**: "Torcida independente de atleticanos na Irlanda. Sem vínculo oficial com o Clube Atlético Mineiro."
- **Tom**: mineiro, bem-humorado, de gente — não corporativo.
- **Site primeiro; app nativo para a área do sócio** ([ADR 0033](adr/0033-app-nativo-da-area-do-socio.md)): tudo que o app faz também existe no site, exceto o que só o nativo permite (push, Wallet nativo, carteirinha offline). A área do sócio no celular continua funcionando no navegador. Feature nova do sócio responde "vai pro app também?". O app não vende nada na primeira versão ([ADR 0036](adr/0036-sem-compra-dentro-do-app.md)) e usa a logo do Galo Irlanda, não o escudo.
- **Fotos reais > ilustração**: o layout precisa funcionar com fotos de celular imperfeitas.
- **Acessibilidade**: alvos de toque ≥ 44 px, contraste alto, funcionar em 360 px de largura.
- **Editável por voluntários**: conteúdo (jogos, notícias, fotos, benefícios) gerenciado pelo painel admin em `/admin` ([ADR 0004](adr/0004-conteudo-no-backend-admin-react.md)).

## Arquitetura

Decisões registradas em [`docs/adr/`](adr/README.md). Resumo:

- Monorepo: `apps/web` (TanStack Start + React + Vite, Cloudflare), `apps/api` (.NET 10, Minimal APIs, Vertical Slice enxuta, Fly.io), `packages/api-client` (gerado do OpenAPI), `packages/shared` (lógica sem DOM comum ao site e ao app) e `packages/tokens` (tokens de design).
- Postgres no Neon (UE), arquivos no Cloudflare R2, login por link mágico com cookie, Stripe para mensalidade.
- O código CRA/MUI atual será removido ([ADR 0013](adr/0013-remocao-codigo-legado.md)).

## Fases

| Fase | Entrega |
|---|---|
| 0 | API + Postgres, login, papéis, admin de posts/jogos/fotos, site público consumindo a API |
| 1 | Área do sócio: perfil, carteirinha (QR + PDF), RSVP, documentos — **feito** |
| 2 | Mensalidade (Stripe Checkout + Customer Portal) — **feito** (adesão: pagou, virou sócio) |
| 3 | Votações (secretas ou abertas), benefícios, fotos com marcação — **feito**; Google Wallet **feito** ([ADR 0017](adr/0017-google-wallet-passe-sincronizado.md); sincronizado com a mensalidade; publicado em produção em 2026-12-02); Apple Wallet pelo site **feito** ([ADR 0037](adr/0037-apple-wallet-pelo-site.md); com atualização automática do passe) |

## Pendências

- Domínio: `galoirlanda.com` ([ADR 0018](adr/0018-deploy-producao.md)); `.ie` fica como opção futura.
- Definir quem detém a conta Stripe enquanto a associação for informal.
- Ensaio fotográfico real num jogo para substituir os placeholders.
