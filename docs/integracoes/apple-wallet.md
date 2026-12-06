# Apple Wallet — carteirinha no iPhone

Decisão: [ADR 0037](../adr/0037-apple-wallet-pelo-site.md). Complementa o [Google Wallet](google-wallet.md).

## Como funciona

1. No iPhone (ou iPad), a carteirinha do site mostra **"Adicionar à Apple Wallet"**: um link para `GET /api/member/card/apple-wallet`.
2. A API monta o `.pkpass` (zip): `pass.json` (dados no idioma da pessoa, mesmo QR da carteirinha), ícone e logo, `manifest.json` (SHA-1 de cada arquivo) e `signature` (PKCS #7 do manifesto, assinado com o certificado do Pass Type ID, com o intermediário WWDR G4 da Apple incluído).
3. O Safari reconhece `application/vnd.apple.pkpass`, mostra o passe e o botão **Adicionar**.

**No app:** o app tem a sessão por token (ADR 0035), que o Safari não tem, e baixar o arquivo para compartilhar só oferece "Salvar em Arquivos". Por isso `GET /api/member/card/apple-wallet/link` (sócio) devolve um endereço de uso curto, `/api/public/apple-wallet/{token}` (anônimo), e o app o abre no Safari. O token é do Data Protection, leva o dono do passe e vale 5 minutos (`AppleWalletLinks`); o endereço usa `Auth__PublicApiUrl` e o app troca só o domínio pelo da API que ele usa. Dá o mesmo passe do botão do site.

## Atualização automática

Com `AppleWallet__WebServiceUrl` (em produção, no `fly.toml`: `https://api.galoirlanda.com/apple-wallet`), o passe leva `webServiceURL` e `authenticationToken`, e o iPhone passa a chamar o web service do PassKit, fora de `/api`:

| Pedido | Slice |
|---|---|
| `POST` / `DELETE /apple-wallet/v1/devices/{aparelho}/registrations/{passType}/{série}` | `RegisterApplePassDevice` / `UnregisterApplePassDevice` |
| `GET /apple-wallet/v1/devices/{aparelho}/registrations/{passType}?passesUpdatedSince=` | `ListUpdatedApplePasses` |
| `GET /apple-wallet/v1/passes/{passType}/{série}` | `GetUpdatedApplePass` (304 sem mudança) |
| `POST /apple-wallet/v1/log` | `ReceiveApplePassLog` (erros do iPhone vão para o log da API) |

Quando nome, idioma, mensalidade ou carteirinha mudam, o `MemberWallet.SyncAsync` chama o `AppleWalletUpdates`: marca a mudança em `apple_wallet_registrations` e manda um aviso vazio pelo APNs (`api.push.apple.com`, HTTP/2, autenticado com o mesmo certificado do passe). O iPhone então pergunta o que mudou e baixa o passe novo.

- O `authenticationToken` é assinado (Data Protection), como o do QR: não fica guardado.
- Registro some quando a pessoa remove o passe, quando o APNs diz que o endereço morreu, ou 30 dias depois de a conta ser excluída (o passe vai anulado antes).
- Sem `WebServiceUrl` (desenvolvimento: a Apple exige HTTPS) o passe sai **estático**.
- Passe salvo **antes** desta etapa não tem o endereço: precisa ser adicionado de novo uma vez.

**Não atualizou no iPhone?** Veja `fly logs`: "O APNs recusou o aviso" (envio) ou "Apple Wallet: ..." (o que o iPhone reclamou). No aparelho, confira *Atualizações automáticas* nos detalhes do passe.

Código: `Integrations/AppleWallet/AppleWallet.cs` (opções e assinatura), `Features/MemberArea/AppleWalletPass.cs` (conteúdo e arquivo do passe), `GetAppleWalletPass.cs` (endpoint). Testes: `AppleWalletTests.cs` (o `ApiFactory` cria uma "Apple" e um certificado de passe de teste e confere a assinatura).

## Configuração (uma vez)

Identificadores (não são segredo, já no `appsettings.json`): Team ID `7R26LNGG2A`, Pass Type ID `pass.com.galoirlanda.card`.

### 1. Pedido de certificado (no Mac)
**Keychain Access → Certificate Assistant → Request a Certificate From a Certificate Authority…** — e-mail da conta da Apple, *Common Name* `Galo Irlanda Pass`, CA em branco, **Saved to disk**. Guarde fora do repositório. O pedido cria a chave privada no *login* keychain: não apague.

### 2. Certificado no portal
developer.apple.com → **Certificates, IDs & Profiles → Certificates → +** → **Pass Type ID Certificate** → `pass.com.galoirlanda.card` → envie o pedido → baixe o `pass.cer`.

### 3. Exportar o `.p12`
Dois cliques no `pass.cer`. Em **login → My Certificates**, o "Pass Type ID: pass.com.galoirlanda.card" precisa ter a setinha (chave junto). Botão direito → **Export** → `.p12` com senha forte (guarde no gerenciador de senhas). Conferir num Terminal à parte (pede a senha): `openssl pkcs12 -info -in galo-pass.p12 -noout` → aparece `Shrouded Keybag` e nenhum `Mac verify error`.

### 4. Segredos
```bash
# Local (só Development)
dotnet user-secrets set "AppleWallet:Certificate" "$(base64 -i ~/Documents/galo-pass.p12)" --project apps/api/src/GaloIrlanda.Api
dotnet user-secrets set "AppleWallet:CertificatePassword" "<senha>" --project apps/api/src/GaloIrlanda.Api
```
Produção: `AppleWallet__Certificate=<base64 do .p12>` e `AppleWallet__CertificatePassword=<senha>` em `apps/api/.env.production` → `fly secrets set` ([deploy](../deploy.md)). Para gerar o base64 sem quebras de linha: `base64 -i galo-pass.p12 | tr -d '\n'`.

### 5. Intermediário da Apple
`apps/api/src/GaloIrlanda.Api/Assets/AppleWallet/AppleWWDRCAG4.cer` — "Worldwide Developer Relations - G4", baixado de apple.com/certificateauthority. É público e vai no repositório; vence em 2030.

## Renovação
O certificado do Pass Type ID vence (veja a data no Keychain). Antes de vencer: repetir os passos 1–4 e trocar o segredo no Fly. Passes já salvos continuam no Wallet; os novos passam a sair com o certificado novo.

## Testando localmente
Com os segredos do passo 4, `npm run dev:api` e `npm run dev:web`. No Mac, abrir `http://localhost:3000/member` mostra o botão do Google (o do Apple só aparece no iPhone/iPad); para ver o passe, baixe direto `http://localhost:5137/api/member/card/apple-wallet` logado e abra o arquivo no Mac (o Wallet do macOS mostra a prévia e acusa assinatura inválida). No iPhone, o teste de verdade é em produção (o Safari do iPhone precisa alcançar a API com HTTPS).
