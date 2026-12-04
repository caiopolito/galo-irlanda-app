# 0031. Site em português e inglês

- Status: Aceito
- Data: 2026-12-04

## Contexto
O time é brasileiro e o site fala português do Brasil, mas há quem torça pelo Galo na Irlanda sem falar português.

## Decisão
- **Idiomas**: `pt-BR` (padrão) e inglês. Português sem prefixo (`/join`); inglês em `/en` (`/en/join`), com os mesmos caminhos ([ADR 0030](0030-rotas-e-nomes-em-ingles.md)). Cada página aponta a outra versão (`hreflang`, `lang`, `og:locale`).
- **Escolha**: botão PT/EN. Navegador que não está em português recebe uma sugestão, **sem redirecionamento forçado**. A escolha fica no navegador e, para quem tem conta, em `users.locale` (o cadastro e a adesão já levam o idioma).
- **O que é traduzido**: tudo o que se lê no site: público, cadastro, adesão, área do sócio, conta, privacidade, telas de erro **e o admin**.
- **Mensagens da API**: a API responde no idioma pedido (`Accept-Language`), com arquivos de recursos; o contrato não muda.
- **Fora do site**: e-mails, Checkout e portal do Stripe, passe do Google Wallet e PDF da carteirinha seguem o idioma da pessoa. Nomes de produto no Stripe: conferir o que dá para traduzir.
- **Biblioteca**: Paraglide (`@inlang/paraglide-js`). Textos em `apps/web/messages/{pt-BR,en}.json`; o código gerado (`src/paraglide`) não entra no repositório e é compilado antes de checar tipos, testar e buildar. Um teste compara os dois arquivos: **chave ou variável faltando quebra o `test:web`** (o Paraglide sozinho deixa passar).
- **Idioma pela URL**: o Paraglide separa o idioma por pedido no servidor e o roteador tira e põe o `/en`.
- **Conteúdo digitado no admin**: fica em português no lançamento. Depois, campos em inglês **opcionais** para textos curtos (eventos, benefícios, kit, cidades e marcos), caindo para o português quando vazios. Notícias ficam em português.
- **Texto em inglês** é escrito para manter o humor, não traduzido ao pé da letra. Glossário: sócio → *member*; "A Massa" e "Galo" não se traduzem. As regras do produto valem nos dois idiomas (horário de Dublin e Brasília, aviso legal, não inventar dados).
- **Datas e dinheiro** formatados pelo idioma; os fusos não mudam ([ADR 0009](0009-fuso-horario-utc.md)).

## Entrega
1. Rotas em inglês e redirecionamentos (ADR 0030), sem mudar texto.
2. Base de tradução, site público, cadastro e adesão.
3. Área do sócio, conta, e-mails, Stripe, Wallet, PDF e mensagens da API.
4. Telas do admin.
5. Campos opcionais em inglês no conteúdo digitado no admin.
6. Papel `socio` → `member` (ADR 0030).

## Prova (2026-12-04)
Paraglide 3.3.0 e react-i18next 18.0.3 foram testados numa cópia descartável, traduzindo o cabeçalho e uma tela do admin. Os dois passaram: renderização no runtime dos Workers (local), 120 pedidos simultâneos sem mistura de idioma, hidratação, troca de idioma, tela só de navegador, os 73 testes e o servidor de desenvolvimento. O react-i18next tem menos peças (sem código gerado; tradução faltando quebra a checagem de tipos). Escolhido o Paraglide: pesou menos (+10 KB contra +20 KB comprimidos, nessa fatia), leva ao navegador só as mensagens usadas e traz o `/en` pronto.

## Consequências
- Todo texto novo nasce nos dois idiomas; o `CLAUDE.md` e o `DESIGN.md` mudam junto.
- Páginas em inglês podem mostrar conteúdo do admin em português.
- Um passo de compilação a mais e uma checagem de tradução nossa.
- Links `<a>` simples, redirecionamentos por `history` e âncoras antigas precisam passar pela localização do endereço, ou o `/en` se perde.
- A prova do runtime dos Workers foi local: confirmar no primeiro deploy.
