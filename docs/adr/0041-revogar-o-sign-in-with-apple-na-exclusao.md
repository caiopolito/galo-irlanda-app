# 0041. Revogar o Sign in with Apple na exclusão da conta

- Status: Aceito
- Data: 2026-12-07

## Contexto
A Apple exige que, ao excluir a conta, o app que oferece *Sign in with Apple* revogue o acesso ([TN3194](https://developer.apple.com/documentation/technotes/tn3194-handling-account-deletions-and-revoking-tokens-for-sign-in-with-apple)). A revogação precisa de um refresh ou access token, e a API não guardava nenhum. Complementa o [0040](0040-entrada-e-contas-no-app.md).

## Decisão
- **Guardar o refresh token ao entrar**, em `apple_tokens`, cifrado com o Data Protection. No app, ele sai da troca do `authorizationCode` que vai junto do `id_token`; no site, da troca que o OpenID Connect já faz.
- **Um token por cliente** (Services ID do site e App ID do app), revogado com o mesmo `client_id`: a Apple não documenta que revogar um vale para os outros.
- **Revogar na exclusão** (`DeleteAccount`), depois de gravar. Se a Apple falhar, a conta é excluída do mesmo jeito e o erro vai para o log; entrar também não depende da troca do código.
- Fronteira de I/O: `IAppleTokens`.

## Consequências
- Quem entrou pela Apple antes disto não tem token guardado: ganha um na próxima entrada. Sem entrar de novo, a exclusão não revoga, e a pessoa pode remover o acesso nos Ajustes do iPhone.
- Revogação que falha não é repetida.
- A troca do código no app usa os segredos `Auth__Apple__KeyId|PrivateKey`, que o site já usa.
- O token não entra no "baixar meus dados" (é segredo).
