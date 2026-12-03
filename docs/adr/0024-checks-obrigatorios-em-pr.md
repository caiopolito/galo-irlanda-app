# 0024. Checks obrigatórios em PR para a main

- Status: Aceito
- Data: 2026-12-03

## Contexto
No [ADR 0018](0018-deploy-producao.md) os testes rodavam no `deploy.yml`, depois do merge na `main`: eles travavam o deploy, não o merge. Uma PR com teste quebrado podia entrar na `main` (e só então o deploy parava). O repositório é público, então rulesets são gratuitos.

## Decisão
- **`.github/workflows/ci.yml`** tem os dois jobs de checagem (`API · testes` e `Web · Biome, tipos e testes`) e roda em `pull_request` para a `main` e em `workflow_call`.
- **`deploy.yml`** chama o `ci.yml` (`uses: ./.github/workflows/ci.yml`) e os jobs de deploy dependem dele. Uma definição só: o que trava o merge é o que trava o deploy.
- **Ruleset na `main`** (Settings → Rules): exige PR e os dois checks, sem ninguém na lista de bypass (nem o dono), e bloqueia exclusão e force-push. Não exige aprovação de review (equipe de uma pessoa só por enquanto).
- **Sem filtro `paths:`** no gatilho da PR: um check obrigatório que nunca começa deixa a PR esperando para sempre. Se um dia for preciso filtrar, o filtro vai dentro do job (job pulado conta como aprovado). Isso ajusta a intenção de filtros por caminho do [ADR 0001](0001-monorepo.md) sem alterá-lo.

## Consequências
- PR com teste, Biome ou tipos quebrados não faz merge.
- Mais minutos de Actions (grátis em repositório público) e o merge espera o Testcontainers (alguns minutos).
- Os nomes dos checks precisam bater com o ruleset; renomear um job exige atualizar o ruleset.
- Um check só pode ser escolhido no ruleset depois de ter rodado nos últimos 7 dias: o ruleset entra depois da primeira PR com o `ci.yml`.
