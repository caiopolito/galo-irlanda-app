# 0035. Sessão no app nativo

- Status: Proposto
- Data: 2026-12-04

## Contexto
O login é por link mágico e a sessão vive num cookie `HttpOnly` ([ADR 0006](0006-auth-magic-link-cookie.md), [ADR 0014](0014-auth-tabelas-proprias.md)). No app nativo ([ADR 0033](0033-app-nativo-da-area-do-socio.md)) cookie é frágil: a persistência depende do armazenamento de cookies do sistema e não dá para controlar onde fica guardado. O link do e-mail também precisa abrir o app, não o navegador. Complementa o ADR 0014; o site não muda.

## Decisão
- **Token opaco por aparelho**: `ConsumeMagicLink` e `ConfirmSignup` aceitam `client: "native"` e, nesse caso, devolvem um token de sessão em vez de gravar cookie. A sessão é a mesma do servidor (expira, "sair" e "sair de todos" revogam, aparece na lista de sessões da conta). No banco fica **só o SHA-256 do token**, como nos links de login.
- **Envio**: `Authorization: Bearer <token>`. A API escolhe o esquema pela requisição: com `Authorization`, Bearer; sem, cookie. Políticas e papéis não mudam. O app manda `X-Galo-Csrf: 1` também, para não haver exceção no filtro.
- **Guarda no aparelho**: só no **Keychain** (`expo-secure-store`), nunca em armazenamento comum. Equivale, no nativo, à proibição de token em `localStorage` do ADR 0006.
- **Link mágico abre o app por Universal Links**: o site serve `/.well-known/apple-app-site-association` (Team ID + `com.galoirlanda.app`) cobrindo `/sign-in` e `/sign-up/confirm`, com e sem `/en`. A verificação da carteirinha continua no site ([ADR 0032](0032-verificacao-em-ingles-e-votacoes-bilingues.md)). Sem o app instalado, o link abre o site como hoje. O consumo continua por **POST**, nunca no GET.
- **A decidir antes de aceitar**: código de 6 dígitos no mesmo e-mail, para quando o link abre no navegador do aplicativo de e-mail, em outro aparelho, ou para o revisor da Apple.

## Consequências
- Dois esquemas de autenticação na API, com testes para os dois (o cookie do site não pode mudar de comportamento).
- Um token roubado do aparelho vale até expirar ou ser revogado, como o cookie; a lista de sessões mostra o aparelho para a pessoa sair dele.
- O arquivo de associação depende do Team ID da conta da Apple e precisa ser atualizado se o bundle id mudar.
- Android, depois: `/.well-known/assetlinks.json`, mesma ideia.
