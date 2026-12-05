# Rodar o app no iPhone

## Com o Expo Go (dia a dia)
1. No iPhone: instalar o **Expo Go** (App Store). Precisa aceitar o SDK do projeto (`expo` em `apps/mobile/package.json`).
2. iPhone e computador na mesma rede Wi-Fi.
3. No Windows, uma vez, em PowerShell como administrador:
   ```powershell
   New-NetFirewallRule -DisplayName "Galo dev app (8081)" -Direction Inbound -Action Allow -Protocol TCP -LocalPort 8081 -Profile Private -RemoteAddress LocalSubnet
   ```
4. Na raiz, no **PowerShell ou Terminal do Mac** (no WSL o iPhone não alcança o servidor):
   ```
   npm install
   npm run dev:mobile
   ```
5. Ler o QR code com a **Câmera** do iPhone.

## API: local no desenvolvimento
No Expo Go o app usa a **API local** do mesmo computador (porta 5137) e mostra o endereço no rodapé do início. Só o app publicado usa a de produção.

1. No Windows, uma vez, em PowerShell como administrador:
   ```powershell
   New-NetFirewallRule -DisplayName "Galo dev API (5137)" -Direction Inbound -Action Allow -Protocol TCP -LocalPort 5137 -Profile Private -RemoteAddress LocalSubnet
   ```
2. Em outro terminal, na raiz:
   ```
   npm run db:up
   npm run db:migrate
   npm run dev:api:app
   ```

O `dev:api:app` ouve na rede e **não envia e-mail**, mesmo com a chave do Resend nos segredos locais: o código aparece no log da API, sem limite por endereço. As contas são as do banco local.

Para apontar a produção (gasta a cota de e-mail e os limites valem), no PowerShell: `$env:EXPO_PUBLIC_API_URL="https://api.galoirlanda.com"` e `npm run dev:mobile -- --clear`.

## Entrar
O app pede o e-mail e depois o código de 6 dígitos que vem nele. Valem os limites do site (1 pedido por minuto, 3 a cada 15 minutos, 6 por dia por endereço), e a resposta é a mesma quando o limite estoura ou a conta não existe.

## Carteirinha sem rede
Quem é sócio tem **Minha carteirinha** no início. A última carteirinha e a conta ficam guardadas em arquivo no aparelho e aparecem sem conexão, com a data da cópia; sair apaga as duas. Para testar: abrir a carteirinha uma vez, ligar o modo avião e abrir de novo (no Expo Go o app precisa continuar aberto, porque o código vem do computador).

## Build próprio (*development build*)
Universal Links, *Sign in with Apple* e Google com a identidade do app, Wallet e push não funcionam no Expo Go. O build próprio é feito na nuvem do Expo (EAS), a partir do Windows.

Já configurado: projeto no Expo (`extra.eas.projectId`), capacidades do App ID `com.galoirlanda.app` (*Sign in with Apple*, no grupo de `com.galoirlanda.web`, e *Associated Domains*) e o cliente iOS do Google, no `app.config.ts`. O EAS liga e desliga as capacidades conforme esse arquivo, e envia **só o que está commitado** (`requireCommit`).

Em `apps/mobile`, no PowerShell:
1. `npx eas-cli@latest login`
2. `npx eas-cli@latest device:create` (uma vez por iPhone): abrir o QR no aparelho e instalar o perfil nos Ajustes.
3. `npx eas-cli@latest build --profile development --platform ios`: entrar com a conta da Apple e deixar o EAS criar certificado e perfil. No fim, instalar pelo QR.
4. No iPhone: Ajustes → Privacidade e Segurança → **Modo de Desenvolvedor**.

Dia a dia: `npm run dev:api:app` e `npm run dev:mobile`, abrindo o app **Galo Irlanda**. Com o `expo-dev-client` instalado o `dev:mobile` mira o build próprio; para voltar ao Expo Go, teclar `s` no terminal.

Só precisa de build novo quando mudar algo nativo (pacote com código nativo, `app.config.ts`); mudança de tela e de lógica chega pelo servidor de desenvolvimento.

Num Mac com Xcode também serve `npx expo run:ios --device`.
