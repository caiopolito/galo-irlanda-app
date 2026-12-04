# 0030. Rotas e nomes em inglês

- Status: Aceito
- Data: 2026-12-04

## Contexto
O código e quase toda a API usam inglês, mas os endereços do site, os parâmetros e as âncoras estão em português, e dois prefixos da API também (`/api/socio`, `/api/conta`). Com o site em dois idiomas ([ADR 0031](0031-site-em-portugues-e-ingles.md)), o endereço precisa ser o mesmo nos dois.

## Decisão
- **Convenção**: caminhos do site e da API em inglês, minúsculos, com hífen; parâmetros em inglês (camelCase); âncoras e nomes de arquivo de rota em inglês. Texto que a pessoa lê continua traduzido.

| Antes | Depois |
|---|---|
| `/entrar` | `/sign-in` |
| `/criar-conta`, `/criar-conta/confirmar` | `/sign-up`, `/sign-up/confirm` |
| `/conta` | `/account` |
| `/socio` | `/member` |
| `/seja-socio`, `/seja-socio/dados`, `/seja-socio/obrigado` | `/join`, `/join/details`, `/join/thanks` |
| `/grupo` | `/group` |
| `/carteirinha/{token}` | `/card/{token}` |
| `/privacidade`, `/descadastrar` | `/privacy`, `/unsubscribe` |
| `/admin/eventos` (`novo`), `/admin/noticias` (`novo`) | `/admin/events` (`new`), `/admin/posts` (`new`) |
| `/admin/fotos`, `cidades`, `locais`, `marcos` | `/admin/photos`, `cities`, `venues`, `milestones` |
| `/admin/socios`, `votacoes`, `beneficios`, `documentos` | `/admin/members`, `polls`, `benefits`, `documents` |
| `/admin/configuracoes`, `usuarios`, `historico` | `/admin/settings`, `users`, `history` |
| `?tarifa=`, `?voltar=`, `?cancelado=` | `?plan=`, `?returnTo=`, `?canceled=` |
| `#partidas`, `#cidades`, `#torcida`, `#fotos`, `#escalas`, `#socio` | `#matches`, `#pubs`, `#news`, `#photos`, `#timeline`, `#join` |
| `#carteirinha`, `#jogos`, `#pagamentos`, `#votacao`, `#beneficios` | `#card`, `#matches`, `#billing`, `#polls`, `#benefits` |
| `/api/socio/…`, `/api/conta/…` | `/api/member/…`, `/api/account/…` |

- **Endereços antigos continuam valendo, para sempre**, com redirecionamento permanente que preserva a consulta e a âncora, traduzindo parâmetros e âncoras. Já estão fora do nosso alcance: QR de carteirinha (PDF e Google Wallet), links de indicação, de descadastro, de e-mails e os retornos do Stripe.
- **API em duas etapas** ([ADR 0015](0015-convencoes-modelo-de-dados.md)): os prefixos antigos respondem junto com os novos por uma versão, para abas abertas não quebrarem no deploy, e depois saem.
- **Papel `socio` → `member`** no banco, nas sessões e nas políticas: etapa própria, a **última** deste trabalho, em expandir → contrair.
- Não mudam: `/stripe/webhook`, `/google-wallet/callback` e `/internal/*`, já em inglês e configurados fora do repositório.
- **Comentários do código e documentação continuam em português.**

## Consequências
- Quem lê em português vê endereços em inglês (`/join`).
- Rotas novas seguem a convenção; o `CLAUDE.md` deixa de pedir slug em português no admin.
- Os redirecionamentos viram parte permanente do site, com testes.
