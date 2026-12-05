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

## Build próprio (quando precisar)
Universal Links, *Sign in with Apple* e Google com a identidade do app, Wallet e push não funcionam no Expo Go. Precisam do App ID `com.galoirlanda.app` (no grupo de `com.galoirlanda.web`, ADR 0040) e de um *development build*: `eas build --profile development --platform ios` (conta Expo, iPhone registrado com `eas device:create`) ou `npx expo run:ios --device` num Mac com Xcode. No iPhone: Ajustes → Privacidade e Segurança → Modo de Desenvolvedor.
