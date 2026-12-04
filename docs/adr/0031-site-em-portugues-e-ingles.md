# 0031. Site em português e inglês

- Status: Proposto
- Data: 2026-12-04

## Contexto
O time é brasileiro e o site fala português do Brasil, mas há quem torça pelo Galo na Irlanda sem falar português.

## Decisão
- **Idiomas**: `pt-BR` (padrão) e inglês. Português sem prefixo (`/join`); inglês em `/en` (`/en/join`), com os mesmos caminhos ([ADR 0030](0030-rotas-e-nomes-em-ingles.md)). Cada página aponta a outra versão (`hreflang`, `lang`, `og:locale`).
- **Escolha**: botão PT/EN. Navegador que não está em português recebe uma sugestão, **sem redirecionamento forçado**. A escolha fica no navegador e, para quem tem conta, em `users.locale` (o cadastro e a adesão já levam o idioma).
- **O que é traduzido**: tudo o que se lê no site: público, cadastro, adesão, área do sócio, conta, privacidade, telas de erro **e o admin**.
- **Mensagens da API**: a API responde no idioma pedido (`Accept-Language`), com arquivos de recursos; o contrato não muda.
- **Fora do site**: e-mails, Checkout e portal do Stripe, passe do Google Wallet e PDF da carteirinha seguem o idioma da pessoa. Nomes de produto no Stripe: conferir o que dá para traduzir.
- **Biblioteca**: a escolher **antes de aceitar este ADR**, testando as candidatas (Paraglide, react-i18next) no nosso cenário: TanStack Start com SSR na Cloudflare, prefixo `/en`, telas só no navegador e testes. Requisito: tradução faltando quebra o build ou os testes.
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

## Consequências
- Todo texto novo nasce nos dois idiomas; o `CLAUDE.md` e o `DESIGN.md` mudam junto.
- Páginas em inglês podem mostrar conteúdo do admin em português.
- Mais uma dependência e um passo de build.
