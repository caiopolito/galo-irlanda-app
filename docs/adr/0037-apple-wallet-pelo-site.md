# 0037. Carteirinha no Apple Wallet pelo site

- Status: Aceito
- Data: 2026-12-04

## Contexto
A carteirinha já está no Google Wallet ([ADR 0017](0017-google-wallet-passe-sincronizado.md), [ADR 0019](0019-google-wallet-avisos-de-salvar-e-remover.md)), mas o Google Wallet não existe no iPhone, e boa parte da torcida usa iPhone. O Apple Wallet estava pendente desde o [ADR 0011](0011-carteirinha-wallet.md). A conta do Apple Developer Program foi aprovada (Team ID `7R26LNGG2A`) e o Pass Type ID `pass.com.galoirlanda.card` foi criado. O iPhone adiciona um passe aberto no Safari, sem app: dá para entregar pelo site agora, antes do app nativo ([ADR 0033](0033-app-nativo-da-area-do-socio.md)), que depois reaproveita o mesmo passe.

## Decisão
- **Passe `.pkpass` gerado pela API**: `GET /api/member/card/apple-wallet` (só sócio) devolve o arquivo com `application/vnd.apple.pkpass` e sem nome de arquivo, para o Safari abrir o passe em vez de baixar. Sem configuração, responde 503 e o botão fica "em breve", como no Google.
- **Conteúdo igual ao do Google**: mesmo QR da carteirinha (verificação sempre em inglês, [ADR 0032](0032-verificacao-em-ingles-e-votacoes-bilingues.md)), nome, número, mensalidade, tarifa, validade (fuso de Dublin, [ADR 0009](0009-fuso-horario-utc.md)) e o aviso legal. O passe sai no idioma da pessoa ([ADR 0031](0031-site-em-portugues-e-ingles.md)). Assinatura encerrada: passe anulado (`voided`), equivalente ao `EXPIRED` do Google. Cores do layout; ícone e logo gerados da logo do Galo Irlanda (não o escudo).
- **Assinatura**: `manifest.json` com o SHA-1 de cada arquivo, assinado em PKCS #7 destacado (SHA-256) com o certificado do Pass Type ID e o intermediário da Apple (WWDR G4) incluído. Biblioteca da Microsoft (`System.Security.Cryptography.Pkcs`); nada de terceiros.
- **Configuração**: `AppleWallet:PassTypeId` e `AppleWallet:TeamId` no `appsettings.json` (não são segredo); o `.p12` (base64) e a senha em `AppleWallet__Certificate` e `AppleWallet__CertificatePassword`, só em user-secrets (local) e `fly secrets` (produção). O intermediário da Apple é público e vai embutido na API (`Assets/AppleWallet/AppleWWDRCAG4.cer`).
- **No site**: no iPhone e no iPad o botão vira "Adicionar à Apple Wallet" e abre o endereço da API; nos outros aparelhos continua o Google Wallet.
- **Em duas etapas**:
  1. *Passe estático* (este ADR, entregue): carteirinha reemitida, nome ou mensalidade mudados pedem adicionar de novo.
  2. *Atualização automática* (próximo PR): web service do PassKit (registro do aparelho, passes alterados, passe mais recente, log), tabela de registros, `authenticationToken` por passe e push pelo APNs com o certificado do passe, chamado junto do `MemberWallet.SyncAsync`. A conexão com o APNs fica atrás de uma interface (fronteira de I/O) que o push do app reaproveita. Exige atualizar `/privacy` (o identificador do aparelho passa a ser guardado).

## Consequências
- Sócio com iPhone tem a carteirinha no Wallet já, sem esperar o app.
- Até a segunda etapa, um passe salvo pode ficar desatualizado (ex.: mensalidade que venceu continua "Em dia" no passe). O QR continua sendo a fonte da verdade no pub: a verificação consulta a situação atual.
- O certificado do Pass Type ID **vence** (em geral em um ano) e precisa ser renovado no portal da Apple, com o `.p12` novo no Fly; o dono e a data ficam no `docs/deploy.md`. O intermediário WWDR G4 vence em 2030.
- Um pacote novo na API (`System.Security.Cryptography.Pkcs`, da Microsoft).
