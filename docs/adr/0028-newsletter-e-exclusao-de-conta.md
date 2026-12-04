# 0028. Consentimento para novidades e exclusão de conta

- Status: Aceito
- Data: 2026-12-04

## Contexto
O [ADR 0010](0010-fotos-r2-consentimento.md) exige que o sócio possa exportar e excluir a conta (GDPR art. 15/17), mas isso ainda não existe. Com cadastro aberto ([ADR 0026](0026-contas-sem-pagamento.md)), mais gente deixa dados. A torcida também quer poder mandar novidades a quem concordar, inclusive a quem sair.

## Decisão
- **Consentimento separado da conta**: caixa desmarcada no cadastro e na adesão; guarda-se a data (`users.newsletter_consented_at`); muda a qualquer momento em `/conta`. Quem já tem conta começa sem consentimento.
- **Excluir conta** em `/conta`, com confirmação: anonimização imediata (e-mail `erased+<id>@invalid`, nome "Ex-sócio", `status = 'erased'`); apagam-se telefone, cidade, nome completo (também em `members`), papéis, sessões, links de acesso, presenças e marcações em fotos; o histórico da própria pessoa perde o `changes`; o passe do Wallet é encerrado. O número de sócio não é reaproveitado.
- **"Manter meu nome e e-mail para receber novidades"** (desmarcado): só nome, e-mail e data do consentimento ficam em `newsletter_subscribers`. Se a pessoa criar conta de novo, o registro volta para a conta e sai dessa tabela.
- **Descadastro sem conta**: todo contato tem um link assinado que abre uma página e descadastra por **POST**.
- **Travas**: assinatura em aberto precisa ser cancelada antes; com cancelamento já agendado, a exclusão é permitida com aviso de que o tempo pago se perde. O último admin não pode se excluir. Kit pago e não entregue gera aviso, porque sai da lista de entregas.
- **Exportar lista**: admin baixa em CSV os contatos com consentimento. Escrever e enviar newsletters fica fora desta decisão.
- **Privacidade**: página `/privacidade`, citada no cadastro e na adesão, com o contato `privacy@galoirlanda.com`. Pedido de cópia dos dados é atendido por esse e-mail, até existir a exportação automática.

## Consequências
- O Stripe mantém os registros de pagamento dele, com as obrigações legais próprias.
- Backups ainda contêm o dado apagado até vencerem.
- A caixa `privacy@galoirlanda.com` precisa existir (Mailcow) e ser lida por alguém.
- Antes de enviar a primeira newsletter, o envio precisa incluir o link de descadastro.
