# 0026. Contas sem pagamento

- Status: Aceito
- Data: 2026-12-04

## Contexto
Só tem conta quem paga ([ADR 0008](0008-pagamentos-stripe.md): "pagou, virou sócio") ou quem o admin convida. A torcida quer que qualquer pessoa possa se cadastrar, sem mensalidade, para ter um perfil e entrar no grupo do WhatsApp. Outros benefícios para contas gratuitas ficam para depois. Complementa o [ADR 0014](0014-auth-tabelas-proprias.md): o login continua sendo por link mágico.

## Decisão
- **Níveis**: visitante (sem conta); conta (usuário sem papel): perfil e grupo do WhatsApp; sócio (`socio`): o que já tem; equipe (`editor`, `admin`): painel. Não há papel novo: conta gratuita é um usuário sem linhas em `user_roles`.
- **Cadastro** em `/criar-conta`: nome e e-mail obrigatórios; telefone obrigatório (qualquer país, campo começando em `+353`, sem verificação por SMS); cidade opcional, com Dublin pré-selecionada; novidades por e-mail desmarcado ([ADR 0028](0028-newsletter-e-exclusao-de-conta.md)).
- **Nada vira usuário antes da confirmação**: o pedido fica em `signup_requests` (só o SHA-256 do token, validade de 24 h, apagado pelo cron). O link abre o front, que confirma por **POST**, e a pessoa já entra. Usuários nunca são apagados ([ADR 0015](0015-convencoes-modelo-de-dados.md)), então cadastro falso não pode chegar a `users`.
- **Sem revelar quem está cadastrado**: a resposta é sempre a mesma; e-mail já cadastrado recebe um link de acesso. Limite por IP e por e-mail, como no login.
- **Turnstile** no cadastro, conferido pela API (`ITurnstileVerifier`, fronteira de I/O). `Turnstile__SecretKey` no Fly; a chave do site vai no build do front. Em produção, sem a chave o cadastro responde 503; em desenvolvimento e testes usam-se as chaves de teste ou um fake. O envio de e-mail não muda (Resend).
- **Perfil no usuário**: `users` ganha `full_name`, `phone` e `city_code` (opcionais no banco, porque já há contas sem eles). Em duas etapas: primeiro copia de `members` e grava nos dois; numa versão posterior remove as colunas de `members`. Conta antiga sem telefone é convidada a completar em `/conta`, sem bloqueio.
- **Virar sócio**: telefone passa a ser obrigatório na adesão. Quem está logado usa o e-mail e os dados da conta e só preenche o que faltar.
- **Pagar sem estar logado só com e-mail novo**: se o e-mail já tem conta, o checkout recusa (409) e pede para entrar, porque quem digita pode não ser o dono. Com isso, o cliente do Stripe de um ex-sócio só é reaproveitado para quem está logado (ajusta o [ADR 0025](0025-planos-de-socio-e-kit.md)). O checkout ganha Turnstile e limite por IP. Se a conta surgir entre o checkout e o pagamento, o webhook liga a assinatura a ela sem sobrescrever dados.
- **Endpoints da conta**: grupo novo `/api/conta`, para qualquer usuário autenticado. `/api/socio` continua exigindo o papel `socio`.
- **Depois de entrar**, a pessoa volta para onde estava (só caminhos do próprio site); sem isso, sócio vai para `/socio` e os demais para `/conta`.

## Consequências
- A base passa a ter dados de quem não paga: exigem aviso de privacidade e exclusão de conta (ADR 0028).
- O formulário aberto faz o site mandar e-mail para qualquer endereço: Turnstile e limites reduzem o abuso.
- **O Resend permite 100 e-mails por dia**, divididos entre confirmação de cadastro, links de acesso, boas-vindas e convites. Um dia movimentado pode estourar o limite e deixar gente sem entrar. A forma de cadastro e de login será revista depois, num ADR próprio.
- Recusar o checkout de um e-mail cadastrado revela que a conta existe (como já acontecia com sócios). Turnstile e limite por IP dificultam a varredura.
- O admin passa a ver contas sem papel na lista de usuários.
- As chaves do Turnstile precisam existir em produção **antes** do deploy do cadastro.
