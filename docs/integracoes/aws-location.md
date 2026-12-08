# Amazon Location: endereço a partir do Eircode

Usado só no checkout da loja, na entrega por correio. `POST /api/account/shop/address` chama o `Geocode` do Places v2; a chave fica na API, nunca no app. Não achou, sem chave ou passou do teto: a pessoa digita.

- `IntendedUse = Storage`: o endereço é gravado no pedido, e os termos da AWS exigem. É a cobrança mais cara e fica fora da faixa grátis.
- Teto em memória: 10 buscas por pessoa e 200 no total por dia (`AddressLookupAllowance`). O alerta de orçamento da AWS só avisa.
- Nem sempre vem o número da casa: há Eircode que a AWS só resolve até a rua (`PlaceType: PostalCode`, visto em
  2026-12-07). Sem número na primeira linha, o app pede para a pessoa completar.
- O Eircode não vai para log. Está na página `/privacy`.

## Configurar na AWS
1. **Conta** com cartão, MFA no usuário raiz.
2. **Billing → Budgets**: orçamento mensal de custo (ex.: US$ 5) com aviso por e-mail.
3. **Amazon Location Service**, região **Europe (Ireland) `eu-west-1`** → **API keys → Create API key**:
   - Actions: só `geo-places:Geocode`;
   - Resources: `arn:aws:geo-places:eu-west-1::provider/default`;
   - sem restrição de cliente (quem chama é o servidor);
   - validade: sem expiração, ou uma data anotada para trocar.

## Configurar no projeto
- Local: `dotnet user-secrets set "AwsLocation:ApiKey" "..." --project apps/api/src/GaloIrlanda.Api`
- Produção: `AwsLocation__ApiKey=...` no `apps/api/.env.production` e `fly secrets set` ([deploy.md](../deploy.md)).
- Outra região: `AwsLocation__Region`.

## A conferir antes de abrir
- Testar Eircodes conhecidos, também do interior (nem toda casa tem rua).
- Se os termos pedem crédito ao fornecedor dos dados na tela (Service Terms, seção 82).
