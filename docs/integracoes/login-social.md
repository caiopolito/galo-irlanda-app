# Entrar com Google e Apple

Decisão: [ADR 0039](../adr/0039-entrar-com-google-e-apple.md). Código: `Features/Auth/External*.cs`, `Integrations/Apple/AppleClientSecret.cs`. Testes: `ExternalSignInTests` (um provedor de mentira assina o `id_token`).

## Endereços

| | Produção | Desenvolvimento |
|---|---|---|
| Volta do Google | `https://api.galoirlanda.com/auth/google/callback` | `http://localhost:5137/auth/google/callback` |
| Volta da Apple | `https://api.galoirlanda.com/auth/apple/callback` | não há: a Apple não aceita `localhost` |

O endereço sai de `Auth__PublicApiUrl` (`fly.toml` em produção), não do pedido: atrás do proxy do Fly ele chega em `http`.

## Google (uma vez)
Cloud Console → **Google Auth Platform**: tela de consentimento **External** e **publicada** (em *Testing* só entram os usuários de teste), escopos `openid`, `email`, `profile`; cliente **Web application** com as duas voltas acima.

## Apple (uma vez)
Certificates, Identifiers & Profiles:
1. **App ID** `com.galoirlanda.web` com *Sign in with Apple* (é o primário; o app nativo precisa ficar no mesmo grupo para as contas serem as mesmas).
2. **Services ID** `com.galoirlanda.signin`, ligado ao App ID, domínio `api.galoirlanda.com` e a volta acima.
3. **Key** com *Sign in with Apple*; baixar o `.p8` (só dá uma vez) e anotar o **Key ID**.
4. **Sign in with Apple for Email Communication**: registrar `galoirlanda.com` e `send.galoirlanda.com` (o envelope do Resend), senão e-mail para endereço escondido volta.

## App nativo (ADR 0040)
- **Google**: no mesmo projeto, um cliente **iOS** com o bundle id `com.galoirlanda.app` e o Team ID. Não tem segredo; o identificador está no `apps/mobile/app.config.ts`, que registra também o esquema de volta (o identificador ao contrário). O app usa o fluxo do navegador do sistema (`expo-auth-session`, PKCE e nonce).
- **Apple**: o App ID `com.galoirlanda.app`, com *Sign in with Apple* agrupado no primário `com.galoirlanda.web`; o app usa o `expo-apple-authentication`.
- **API**: `POST /api/auth/native/{google|apple}` com `{ idToken, nonce, fullName, authorizationCode }` (o código, só da Apple) devolve o token da sessão (`SignInWithIdToken`). `NativeIdTokens` confere assinatura e emissor (chaves publicadas pelo provedor), audiência (`Auth:Google:IosClientId` e `Auth:Apple:AppId`, no `appsettings.json`: não são segredo), validade e nonce. O app gera um valor aleatório, manda o **SHA-256** ao provedor e o valor à API. Quem entra segue as regras do site (`ExternalSignIn`). Funciona em produção e local sem os segredos do site. Testes: `NativeSocialSignInTests`.
- No Expo Go os botões não aparecem (o token sairia em nome do Expo): é preciso o build próprio.

## Exclusão da conta (ADR 0041)
O refresh token da Apple fica em `apple_tokens`, cifrado, um por cliente (site e app), e é revogado pelo `DeleteAccount` (`AppleAccess`, `Integrations/Apple/AppleTokens.cs`). Falha da Apple não impede nada: procure "revogar o acesso na Apple" ou "/auth/revoke" no `fly logs`. Para testar de verdade: entrar com a Apple, excluir a conta e conferir em Ajustes → seu nome → Iniciar sessão com a Apple que o Galo Irlanda saiu da lista.

## Segredos

| Nome | Valor |
|---|---|
| `Auth__Google__ClientId` / `Auth__Google__ClientSecret` | do cliente do Google |
| `Auth__Apple__KeyId` | o Key ID |
| `Auth__Apple__PrivateKey` | o `.p8` em base64, numa linha (`base64 -w0 AuthKey_XXXX.p8`; no Mac, `base64 -i arquivo`) |

`ServiceId` e `TeamId` não são segredo e estão no `appsettings.json`. Local: `dotnet user-secrets` com `:` no lugar de `__`. Produção: `.env.production` → `fly secrets set` ([deploy](../deploy.md)). Sem eles, o botão não aparece.

## Quando não entra
O site volta para `/sign-in?error=`: `external` (desistiu ou o provedor recusou; o motivo vai para o `fly logs` como aviso), `link` (já há conta com o e-mail e o Google não é dono dele), `email` (e-mail não verificado), `account` (conta desativada).
