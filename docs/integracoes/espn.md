# Calendário de jogos (ESPN)

Os jogos do Atlético entram sozinhos a partir da API pública da [ESPN](https://www.espn.com.br) ([ADR 0022](../adr/0022-jogos-da-espn.md), que troca a fonte do [0020](../adr/0020-jogos-sincronizados-thesportsdb.md); quem busca é o workflow, [ADR 0023](../adr/0023-espn-buscada-pelo-workflow.md)). O admin cria o evento a partir de um jogo e não digita mais horário, adversário e campeonato.

## Como funciona
1. O workflow **Fixtures** (`.github/workflows/fixtures.yml`) roda todo dia às 07:30 UTC (manhã em Dublin e Brasília). Também roda à mão: Actions → **Fixtures** → *Run workflow*.
2. **O workflow é quem fala com a ESPN**, porque ela responde 403 a IPs do Fly.io (ADR 0023). Ele:
   - lê `GET /internal/fixtures/sources`, que lista as competições ligadas e, para cada uma, os dois endereços a buscar (o time do Atlético tem o id `7632` na ESPN):
     - `{liga}/teams/7632/schedule`: a temporada corrente inteira, com resultados;
     - `{liga}/teams/7632/schedule?fixture=true`: os jogos que ainda vão acontecer, inclusive os da temporada seguinte que a primeira consulta ainda não enxerga (o Campeonato Mineiro de janeiro aparece assim);
   - baixa os 8 JSONs com `curl` (1 s entre pedidos) e monta o corpo com `jq`;
   - envia `POST /internal/fixtures/sync` com `{ "competitions": [{ "slug": "bra.1", "schedules": [<temporada>, <próximos>] }, ...] }`.

   A API (`EspnSchedule`) junta as respostas por id, grava em `fixtures` e responde `{ fetched, created, updated, eventsUpdated, failedCompetitions }`. O workflow imprime a resposta e **fica vermelho** se `failedCompetitions` vier preenchido. O job inteiro leva uns 20 s.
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
- A API da ESPN é **pública e não documentada**: sem chave, sem contrato, sem aviso de mudança. Ela recusa o IP do Fly.io (403, mesmo com `User-Agent` de navegador) mas aceita os runners do GitHub Actions; se isso mudar, o job fica vermelho com `failedCompetitions`.
- Se uma competição falha (a ESPN recusa, o JSON vem ilegível), as outras ainda são gravadas e ela aparece em `failedCompetitions`; o sync do dia seguinte completa. Jogos que somem da fonte **não são apagados** (um evento pode depender deles).
- Status: `STATUS_POSTPONED` vira adiado, `STATUS_CANCELED`/abandonado vira cancelado, jogo encerrado vira finalizado e o resto é agendado. Ainda não vimos um jogo adiado de verdade: se o nome do status for outro, o adiamento aparecerá como mudança de horário no sync seguinte. Jogo sem horário confirmado (`timeValid = false`) fica de fora até ter data.
- Se faltar um jogo, crie o evento à mão (a entrada manual continua no `/admin`).

## Configuração
Só o `Internal__Secret` (o mesmo do cron; o workflow o usa como `INTERNAL_SECRET`). A ESPN não usa chave e a API não a chama.

Em desenvolvimento a API não busca nada: para testar o sync à mão, baixe os dois endereços de `GET /internal/fixtures/sources` e envie o JSON como no corpo acima para `POST http://localhost:5137/internal/fixtures/sync` (cabeçalho `X-Internal-Secret`).

## Trocar de fonte
Outra fonte (TheSportsDB v2 pago, por exemplo) é trocar o que `ListFixtureSources` manda buscar e o `EspnSchedule` que interpreta (devolve `RemoteFixture`). O `external_id` leva o prefixo do provedor (`espn:`), então ids de fontes diferentes não colidem.
