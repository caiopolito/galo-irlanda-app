# Calendário de jogos (TheSportsDB)

Os jogos do Atlético entram sozinhos a partir do [TheSportsDB](https://www.thesportsdb.com) ([ADR 0020](../adr/0020-jogos-sincronizados-thesportsdb.md)). O admin cria o evento a partir de um jogo e não digita mais horário, adversário e campeonato.

## Como funciona
1. O workflow **Fixtures** (`.github/workflows/fixtures.yml`) chama `POST /internal/fixtures/sync?step=N` todo dia às 07:30 UTC (manhã em Dublin e Brasília), repetindo com o `nextStep` devolvido até acabar ([ADR 0021](../adr/0021-sync-de-jogos-em-lotes.md)). Também roda à mão: Actions → **Fixtures** → *Run workflow*.
2. Cada passo consulta até 5 rodadas de uma competição (`eventsround`), guarda só os jogos do Atlético em `fixtures` e responde com `{ step, nextStep, fetched, created, updated, eventsUpdated, failedCompetitions }`. Tudo numa chamada só passaria dos ~100 s que a Cloudflare espera (erro 524).
3. Eventos vinculados a um jogo (`events.fixture_id`) recebem horário, adversário e campeonato. Jogo adiado ou cancelado muda o status do evento; "em votação" e "confirmado" ficam como a torcida decidiu.
4. No `/admin/eventos/novo`, o seletor **Jogo do calendário** lista os jogos que ainda não têm evento. O título nasce `Atlético x Adversário` (Atlético sempre primeiro) e pode ser editado depois. Nos eventos já existentes, o cartão **Calendário de jogos** vincula ou desvincula.

## Competições
Definidas em `Features/Fixtures/FixtureCompetitions.cs`:

| Competição | Liga no TheSportsDB | Rodadas consultadas |
|---|---|---|
| Brasileirão | 4351 | 1–38 |
| Copa do Brasil | 4725 | 0, 1, 64, 128 e mata-mata |
| Sul-Americana | 4724 | 1–6 e mata-mata |
| Libertadores | 4501 | desligada (o Galo não joga em 2026) |

Mata-mata: códigos reservados da fonte (16 oitavas, 32, 125 quartas, 150 semi, 160 terceiro lugar, 170, 200 final). A "rodada 0" da Copa do Brasil junta várias fases. O Campeonato Mineiro (liga 5763) fica de fora de propósito. Para ligar a Libertadores ou incluir outra liga, edite a lista e confira os códigos de rodada com `GET {BaseUrl}/{chave}/eventsround.php?id=LIGA&r=RODADA&s=ANO`.

A temporada é o **ano do relógio da API**. Em janeiro, se a fonte ainda não tem a temporada nova, o sync termina sem novidade (sem erro).

## Limites da fonte
- Plano grátis: **30 requisições por minuto**; ao passar disso vem `429` (Cloudflare, erro 1015) com `retry-after`. Nos testes o `429` apareceu antes dos 30 por minuto, por isso o adaptador espera 4 s entre pedidos (`TheSportsDb__MinIntervalMs`) e, no `429`, espera o `retry-after` e tenta de novo (`TheSportsDb__MaxAttempts`, padrão 4).
- Um sync completo faz uns 60 pedidos em 14 lotes (uns 20 s cada, mais a espera de um eventual 429). Se um lote falha, os outros ainda são gravados e a competição aparece em `failedCompetitions`; o sync do dia seguinte completa.
- No plano grátis só `eventsround` devolve a rodada inteira (`eventsnext` traz 1 jogo, `eventsseason` 15, `eventsday` 3); por isso a varredura é rodada a rodada. Um plano pago (US$ 9/mês no Single Developer) tiraria esses cortes.
- É um serviço comunitário, sem contrato: pode haver atraso ou lacuna. Se faltar um jogo, crie o evento à mão (a entrada manual continua no `/admin`).

## Configuração
| Variável | Padrão | Uso |
|---|---|---|
| `TheSportsDb__ApiKey` | `123` | chave pública de demonstração (não é segredo); uma chave paga iria em `fly secrets` |
| `TheSportsDb__MinIntervalMs` | `4000` | intervalo mínimo entre pedidos |
| `TheSportsDb__MaxAttempts` | `4` | tentativas por pedido quando vem `429` |
| `Internal__Secret` | — | o mesmo do cron; o workflow o usa como `INTERNAL_SECRET` |

Em desenvolvimento: `curl -X POST "http://localhost:5137/internal/fixtures/sync?step=0" -H "X-Internal-Secret: ..."` com o `Internal__Secret` configurado; repita com o `nextStep` da resposta (sem `step`, só o primeiro lote roda).

## Trocar de fonte
`IFootballFixtures` é a única fronteira: outra fonte (API-Football paga, por exemplo) é uma nova implementação que devolve `RemoteFixture`. O `external_id` leva o prefixo do provedor (`tsdb:`), então ids de fontes diferentes não colidem.
