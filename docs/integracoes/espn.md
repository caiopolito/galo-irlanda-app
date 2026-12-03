# Calendário de jogos (ESPN)

Os jogos do Atlético entram sozinhos a partir da API pública da [ESPN](https://www.espn.com.br) ([ADR 0022](../adr/0022-jogos-da-espn.md), que troca a fonte do [0020](../adr/0020-jogos-sincronizados-thesportsdb.md)). O admin cria o evento a partir de um jogo e não digita mais horário, adversário e campeonato.

## Como funciona
1. O workflow **Fixtures** (`.github/workflows/fixtures.yml`) chama `POST /internal/fixtures/sync` todo dia às 07:30 UTC (manhã em Dublin e Brasília). Também roda à mão: Actions → **Fixtures** → *Run workflow*.
2. Para cada competição ligada o sync faz **duas chamadas** (o time do Atlético tem o id `7632` na ESPN):
   - `{liga}/teams/7632/schedule`: a temporada corrente inteira, com resultados;
   - `{liga}/teams/7632/schedule?fixture=true`: os jogos que ainda vão acontecer, inclusive os da temporada seguinte que a primeira consulta ainda não enxerga (o Campeonato Mineiro de janeiro aparece assim).

   Os dois resultados são juntados por id, gravados em `fixtures` e a resposta traz `{ fetched, created, updated, eventsUpdated, failedCompetitions }`. São 8 chamadas, uns 10 s no total, então cabe folgado nos ~100 s que a Cloudflare espera.
3. Eventos vinculados a um jogo (`events.fixture_id`) recebem horário, adversário e campeonato. Jogo adiado ou cancelado muda o status do evento; "em votação" e "confirmado" ficam como a torcida decidiu.
4. No `/admin/eventos/novo`, o seletor **Jogo do calendário** lista os jogos que ainda não têm evento. O título nasce `Atlético x Adversário` (Atlético sempre primeiro) e pode ser editado depois. Nos eventos já existentes, o cartão **Calendário de jogos** vincula ou desvincula.

## Competições
Definidas em `Features/Fixtures/FixtureCompetitions.cs`:

| Competição | Código na ESPN | Rodada gravada |
|---|---|---|
| Brasileirão | `bra.1` | número (1–38) |
| Copa do Brasil | `bra.copa_do_brazil` | fase |
| Sul-Americana | `conmebol.sudamericana` | fase |
| Campeonato Mineiro | `bra.camp.mineiro` | fase |
| Libertadores | `conmebol.libertadores` | desligada (o Galo não joga em 2026) |

- A ESPN **não informa o número da rodada** do Brasileirão: o sync numera os jogos pela ordem de data dentro do ano (o jogo adiado ou antecipado pode deslocar a conta). Nas outras competições a rodada é o nome da fase, em português ("Fase de grupos", "Quinta fase", "Oitavas de final", "Quartas de final", "Semifinal", "Final"); o que a ESPN escrever e não estiver na tabela segue como veio.
- Horizonte: o sync grava **tudo que a ESPN já publicou**. Hoje isso inclui o Mineiro de janeiro de 2027; o Brasileirão e as copas de 2027 entram no dia seguinte à publicação do calendário. Não há corte de data no nosso lado.
- Para ligar a Libertadores ou incluir outra liga, edite a lista (o código da liga está na URL de `espn.com/soccer/...`; teste com `GET {BaseUrl}/{liga}/teams/7632/schedule`).

## Limites e riscos
- A API é **pública e não documentada**: sem chave, sem contrato, sem aviso de mudança. O adaptador vai devagar (500 ms entre pedidos, `Espn__MinIntervalMs`) e tenta de novo em `429`/`5xx` (`Espn__MaxAttempts`, padrão 3).
- Se uma competição falha, as outras ainda são gravadas e ela aparece em `failedCompetitions`; o sync do dia seguinte completa. Jogos que somem da fonte **não são apagados** (um evento pode depender deles).
- Status: `STATUS_POSTPONED` vira adiado, `STATUS_CANCELED`/abandonado vira cancelado, jogo encerrado vira finalizado e o resto é agendado. Ainda não vimos um jogo adiado de verdade: se o nome do status for outro, o adiamento aparecerá como mudança de horário. Jogo sem horário confirmado (`timeValid = false`) fica de fora até ter data.
- Se faltar um jogo, crie o evento à mão (a entrada manual continua no `/admin`).

## Configuração
| Variável | Padrão | Uso |
|---|---|---|
| `Espn__BaseUrl` | `https://site.api.espn.com/apis/site/v2/sports/soccer/` | endereço base |
| `Espn__MinIntervalMs` | `500` | intervalo mínimo entre pedidos |
| `Espn__MaxAttempts` | `3` | tentativas por pedido em `429`/`5xx` |
| `Internal__Secret` | — | o mesmo do cron; o workflow o usa como `INTERNAL_SECRET` |

Em desenvolvimento: `curl -X POST http://localhost:5137/internal/fixtures/sync -H "X-Internal-Secret: ..."` com o `Internal__Secret` configurado.

## Trocar de fonte
`IFootballFixtures` é a única fronteira: outra fonte (TheSportsDB v2 pago, por exemplo) é uma nova implementação que devolve `RemoteFixture`. O `external_id` leva o prefixo do provedor (`espn:`), então ids de fontes diferentes não colidem.
