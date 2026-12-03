# 0022. Jogos do Atlético vindos da ESPN

- Status: Aceito (quem busca foi alterado pelo 0023)
- Data: 2026-12-03

## Contexto
O [ADR 0020](0020-jogos-sincronizados-thesportsdb.md) escolheu o TheSportsDB gratuito e o [0021](0021-sync-de-jogos-em-lotes.md) fatiou o sync em lotes por causa do corte de ~100 s da Cloudflare (524). Na prática a abordagem ficou frágil: o plano grátis só devolve a rodada inteira no `eventsround`, então um sync fazia uns 60 pedidos, espaçados por causa do limite de 30 req/min, e qualquer `429` com `retry-after` longo (120 s em teste) estourava um lote. O primeiro passo ao vivo já tomou 524 mesmo com 10 rodadas por lote.

Em 2026-12-03 foram pesquisadas as alternativas (resumo): API-Football e football-data.org não cobrem as três competições de graça; o TheSportsDB v2 pago (US$ 9/mês) traria o time inteiro numa chamada, mas não foi possível ver a resposta sem assinar; o feed ICS do fixtur.es é não oficial e não traz rodada nem status; SofaScore, FotMob e o site do clube bloqueiam. A API pública da ESPN respondeu sem chave, do computador e de um runner do GitHub Actions, com a temporada inteira do Atlético em UTC.

## Decisão
- **A fonte passa a ser a ESPN** (`https://site.api.espn.com/apis/site/v2/sports/soccer/{liga}/teams/7632/schedule`). Para cada competição o sync faz duas chamadas: a temporada corrente e `?fixture=true` (jogos futuros, inclusive da temporada seguinte). O TheSportsDB sai do código.
- **Competições** em `FixtureCompetitions`: Brasileirão (`bra.1`), Copa do Brasil (`bra.copa_do_brazil`), Sul-Americana (`conmebol.sudamericana`) e agora o **Campeonato Mineiro** (`bra.camp.mineiro`). Libertadores (`conmebol.libertadores`) segue cadastrada e desligada.
- **Horizonte**: o sync grava tudo o que a ESPN já publicou (hoje, o Mineiro até janeiro de 2027). Não há corte de data nosso, e o calendário de 2027 do Brasileirão e das copas entra quando a fonte o publicar.
- **Rodada**: a ESPN não traz o número no Brasileirão, então o sync numera os jogos pela ordem de data dentro do ano; nas demais competições a rodada é o nome da fase, traduzido quando conhecido.
- **Sync numa requisição só**: `POST /internal/fixtures/sync` (sem `step`/`nextStep`) faz as ~8 chamadas em uns 10 s. O workflow vira uma chamada com `curl --retry`. **Isto substitui o [0021](0021-sync-de-jogos-em-lotes.md).**
- **`external_id` passa a ser `espn:{id}`**. A migration apaga os `fixtures` `tsdb:` que nenhum evento usa (o próximo sync os refaz). Os `tsdb:` ligados a um evento ficam até o admin desvincular e ligar de novo ao jogo `espn:`.
- Do [0020](0020-jogos-sincronizados-thesportsdb.md) permanecem a tabela `fixtures`, `events.fixture_id`, o título `Atlético x Adversário`, as regras de adiamento e `IFootballFixtures` como fronteira de I/O com fake nos testes. Só a fonte mudou (e a interface agora pede "uma competição" em vez de "uma rodada").
- Config: `Espn__BaseUrl`, `Espn__MinIntervalMs` (500) e `Espn__MaxAttempts` (3).

## Consequências
- O sync passa de uns 60 pedidos para 8; não há mais lotes, 524 nem espera de `retry-after` de minutos.
- Dependemos de uma API **não documentada e sem contrato**: ela pode mudar ou bloquear sem aviso. Mitigações: adaptador atrás de `IFootballFixtures` (trocar é uma nova implementação, p. ex. TheSportsDB v2 pago), falha de uma competição não derruba as outras e jogos que somem da fonte não são apagados. O uso é de uns 8 pedidos por dia, de um site de torcida sem fins lucrativos.
- Ainda não foi observado um jogo adiado na ESPN; o adaptador entende `STATUS_POSTPONED` e `STATUS_CANCELED`, e uma remarcação sem esse status chega como mudança de horário.
- Não foi testado a partir do Fly.io; o primeiro disparo do workflow (que roda no GitHub Actions) já valida o caminho de produção.
- A rodada do Brasileirão é uma contagem: jogo adiado ou antecipado pode deslocá-la.
