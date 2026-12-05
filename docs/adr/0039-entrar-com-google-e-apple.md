# 0039. Entrar com Google e Apple

- Status: Aceito
- Data: 2026-12-05

## Contexto
A entrada é só por link mágico ([ADR 0006](0006-auth-magic-link-cookie.md), [ADR 0014](0014-auth-tabelas-proprias.md)): cada sessão nova gasta um e-mail de uma cota de 100 por dia, compartilhada com cadastros e boas-vindas. Antes de divulgar o site, a maior parte das entradas não deveria depender de e-mail. Complementa o 0014 e muda uma regra do [ADR 0026](0026-contas-sem-pagamento.md).

## Decisão
- **Google e Apple por OpenID Connect**, com o handler do ASP.NET (state, nonce, PKCE no Google e validação do token). A sessão continua a mesma (cookie + tabela `sessions`). **O link por e-mail fica**, para recuperação e para quem não tem essas contas, atrás de "Outras opções": Google e Apple vêm primeiro.
- **Rotas fora de `/api`** (`/auth/{provedor}/start` e `/auth/{provedor}/callback`): quem volta é o navegador vindo do provedor, sem o header anti-CSRF. A Apple volta por POST, então os cookies de correlação dela são `SameSite=None`.
- **Qual conta entra**: primeiro pela ligação guardada em `external_logins` (`provider` + `sub`); senão, pela conta com o mesmo **e-mail verificado**. O Google só entrega uma conta existente quando é dono do endereço (Gmail ou domínio do Workspace, claim `hd`); nos outros casos a pessoa entra pelo link por e-mail.
- **Sem conta, cria na hora** com nome e e-mail do provedor, **sem telefone** (muda o 0026, que exigia telefone em toda conta nova). O site pede o telefone depois, sem travar nada; salvar o perfil continua exigindo. Novidades seguem desmarcadas.
- **Configuração**: sem credenciais o provedor não é registrado e o botão não aparece. O "client secret" da Apple é um JWT assinado na hora com a chave `.p8`.
- **Exclusão de conta** apaga a ligação ([ADR 0028](0028-newsletter-e-exclusao-de-conta.md)).

## Consequências
- Entrar por Google ou Apple não gasta e-mail, e criar conta assim dispensa a confirmação.
- Há contas sem telefone, e o grupo do WhatsApp ([ADR 0027](0027-whatsapp-so-para-contas.md)) abre para quem tem conta Google ou Apple sem passar pelo Turnstile.
- Quem comanda a conta do Google ou da Apple de alguém entra no site, como quem comanda o e-mail já entrava.
- Quem esconde o e-mail na Apple e já tinha conta com outro endereço fica com uma segunda conta; ligar um provedor estando logado é trabalho futuro. E-mails para endereços escondidos só chegam com o domínio de envio registrado na Apple.
- O app nativo, se oferecer Google, precisa oferecer Apple (diretriz 4.8); o App ID do app fica no grupo do App ID primário (`com.galoirlanda.web`).
