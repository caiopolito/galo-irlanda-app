# 0021. Sync de jogos em lotes

- Status: Substituído por 0022
- Data: 2026-12-03

## Contexto
O [ADR 0020](0020-jogos-sincronizados-thesportsdb.md) previa um único `POST /internal/fixtures/sync` por dia. No primeiro disparo em produção (workflow **Fixtures**) a resposta foi `524`: o sync faz uns 60 pedidos ao TheSportsDB, espaçados em 4 s por causa do limite de 30 req/min, e leva alguns minutos, mas a Cloudflare, na frente da API, desiste de esperar a resposta depois de ~100 s. Quando ela fecha a conexão a API cancela o trabalho, então nada foi gravado.

## Decisão
- O endpoint passa a receber `step` (posição do lote, padrão 0) e cuida de **um lote**: até 10 rodadas (`FixtureCompetitions.RoundsPerBatch`) de uma competição, uns 40 s. A resposta traz `step`, `nextStep` (vazio no último lote), as contagens do lote e `failedCompetitions`. Passo fora dos lotes → `404`.
- Os lotes saem de `FixtureCompetitions.Batches` (competições ligadas, em ordem), então ligar uma competição ou mudar as rodadas não mexe no workflow.
- O workflow `fixtures.yml` chama o endpoint em laço (`step=0`, depois o `nextStep` devolvido) até acabar, com `--max-time 150` e duas repetições por lote (`--retry-all-errors`, seguras: o upsert é idempotente). Hoje são 8 chamadas.
- Cada lote grava ao terminar, então uma falha no meio não perde os lotes anteriores; o sync do dia seguinte completa o resto.
- O restante do 0020 (tabela `fixtures`, vínculo com eventos, adaptador com intervalo e `retry-after`, uma vez por dia) continua valendo.

## Consequências
- Nenhuma requisição passa de ~1 minuto, longe do corte da Cloudflare, e o consumo da fonte continua o mesmo.
- Quem chamar o endpoint à mão precisa repetir com `nextStep`; sem `step` só o primeiro lote roda.
- Se o limite da fonte mudar e o espaço entre pedidos aumentar, `RoundsPerBatch` precisa diminuir para o lote caber em ~100 s.
