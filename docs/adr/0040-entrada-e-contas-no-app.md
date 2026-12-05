# 0040. Entrada e criação de conta no app

- Status: Aceito
- Data: 2026-12-05

## Contexto
Os ADRs [0033](0033-app-nativo-da-area-do-socio.md), [0035](0035-sessao-no-app-nativo.md) e [0036](0036-sem-compra-dentro-do-app.md) foram aceitos. Entre a proposta e o aceite o site ganhou entrada com Google e Apple ([ADR 0039](0039-entrar-com-google-e-apple.md)), o 0035 deixava em aberto o código por e-mail, e faltava decidir se dá para criar conta no app. Complementa o 0035 e o 0039.

## Decisão
- **Três formas de entrar no app**: Apple, Google e e-mail (link com Universal Links **e um código de 6 dígitos no mesmo e-mail**, que resolve o "a decidir" do 0035).
- **Apple e Google nativos**: o app obtém o `id_token` no próprio aparelho e a API o valida (assinatura do provedor, emissor, audiência do app e nonce) num endpoint próprio, que devolve o token de sessão do 0035. As regras de qual conta entra são as do 0039, no mesmo código.
- **Mesma pessoa no site e no app**: o App ID do app (`com.galoirlanda.app`) entra no grupo do App ID primário do *Sign in with Apple* (`com.galoirlanda.web`), para o `sub` ser o mesmo; o cliente iOS do Google fica no mesmo projeto do cliente do site.
- **Código por e-mail**: mesma validade curta e uso único do link, poucas tentativas, consumo atômico, só o hash no banco e dentro dos limites por endereço que já existem.
- **Conta nova no app só por Apple ou Google**. O cadastro por e-mail continua no site, onde há o Turnstile; no app não há formulário de cadastro. Sem compra (0036), a conta nova é uma conta sem ser sócio.

## Consequências
- Nenhuma proteção nova contra robôs no app agora; se o cadastro por e-mail for para o app, precisa de App Attest e de outro ADR.
- A API passa a ter dois caminhos para Google e Apple (redirecionamento do site e `id_token` do app), com testes para os dois.
- A Apple exige exclusão de conta dentro do app (já existe na API) e, para quem usa *Sign in with Apple*, a revogação do acesso na Apple ao excluir. Hoje a API não guarda token da Apple: **resolver antes de enviar o app para revisão**.
- Quem entrou no site com Google ou Apple entra no app com o mesmo botão, sem gastar e-mail.
