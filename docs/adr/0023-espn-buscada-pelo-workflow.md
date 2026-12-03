# 0023. ESPN buscada pelo workflow, não pela API

- Status: Aceito
- Data: 2026-12-03

## Contexto
O [ADR 0022](0022-jogos-da-espn.md) fez a API chamar a ESPN (duas chamadas por competição). Em produção as quatro competições falharam com **403**: a ESPN recusa o IP do Fly.io em ~20 a 300 ms. O mesmo endereço responde 200 do computador de desenvolvimento e de um runner do GitHub Actions. Mandar o `User-Agent` de um navegador pela API não mudou nada (testado em produção), então o bloqueio é por IP. A imagem da API não tem shell nem `curl`, o que impede diagnosticar de dentro do Fly.

## Decisão
- **Quem busca na ESPN é o workflow `fixtures.yml`** (GitHub Actions); a API passa a só interpretar e gravar. `IFootballFixtures`, `EspnClient` e `Espn__*` saem do código.
- **`GET /internal/fixtures/sources`** diz o que buscar: as competições ligadas e os dois endereços de cada uma (`EspnSchedule.Urls`). A lista continua só em `FixtureCompetitions`; o workflow não repete slugs.
- **`POST /internal/fixtures/sync`** recebe `{ competitions: [{ slug, schedules: [<json da ESPN>, ...] }] }`. A API junta temporada e próximos jogos por id, aplica as regras do ADR 0022 (rodada numerada no Brasileirão, fases em português, status) e grava. Competição que não veio no corpo, ou veio ilegível, entra em `failedCompetitions` e as outras são gravadas.
- O workflow **falha** (job vermelho) quando `failedCompetitions` não está vazio, para o problema aparecer sem olhar log.
- Do [0022](0022-jogos-da-espn.md) permanecem a fonte (ESPN), as competições, o horizonte sem corte de data, a tabela `fixtures` e os ids `espn:`. Muda só **quem** faz a chamada.

## Consequências
- O bloqueio de IP deixa de ser problema para a API; passa a depender de a ESPN continuar aceitando os runners do GitHub Actions (testado em 2026-12-03, dois disparos em produção, 76 jogos).
- Os testes de integração postam JSON no formato da ESPN, sem fake de HTTP; o parser tem testes próprios (`EspnSchedule`).
- O sync depende do workflow: sem o GitHub Actions, nada atualiza (o `/admin` continua aceitando jogos à mão). Rodar à mão: Actions → **Fixtures** → *Run workflow*.
- O corpo do `POST` tem algumas centenas de KB (o Brasileirão sozinho passa de 300 KB), bem abaixo do limite de corpo da API.
- Trocar de fonte volta a ser trocar o que o workflow busca e o `EspnSchedule` que interpreta.
