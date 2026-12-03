# 0020. Jogos do Atlético sincronizados do TheSportsDB

- Status: Aceito (fonte substituída por 0022)
- Data: 2026-12-02

## Contexto
Todo jogo do Galo era digitado à mão no `/admin` (adversário, competição, horário). Dá trabalho, e o horário muda quando a TV ou a CBF remarca. Um `Event` do tipo jogo é uma **exibição da torcida** (cidade, local, vagas, RSVP), não o jogo em si; o que vem da fonte externa é só a partida.

Fontes avaliadas em 2026-12-02:
- **API-Football**: o plano grátis só libera as temporadas 2022–2024; o plano pago foi descartado por custo.
- **football-data.org**: o plano grátis cobre só o Brasileirão; Copa do Brasil, Libertadores e Sudamericana exigem plano pago.
- **ge.globo**: não oferece API nem calendário; os dados estão embutidos nas páginas e os endpoints são internos. Scraping descartado.
- **TheSportsDB**: cobre Brasileirão, Copa do Brasil e Sudamericana (inclusive mata-mata) e é gratuito. Limite de 30 requisições por minuto (`429` com `retry-after` ao estourar; na prática caiu antes disso nos testes). Alguns endpoints cortam resultados no plano grátis (`eventsnext` devolve 1 jogo, `eventsseason` 15, `eventsday` 3); só `eventsround` devolve a rodada inteira.

## Decisão
- **Tabela `fixtures`**: espelho da partida na fonte, sem cidade, local nem RSVP e sem aparecer no site. Chave natural `external_id` (`idEvent` do TheSportsDB, único). Guarda horário de início (UTC), adversário, mando (`is_home`), competição, rodada/fase como texto da fonte, `status` (`scheduled`, `postponed`, `cancelled`, `finished`) e `synced_at`. Fica fora do `audit_log` (só o sync escreve) e não implementa `IPublicContent`.
- **`events.fixture_id`** (nulo, único, FK `ON DELETE SET NULL`): evento sem fixture continua como sempre (encontros, jogos digitados à mão). Evento com fixture recebe horário, adversário, competição e `postponed`/`cancelled` do sync, e esses campos ficam somente leitura no `/admin` (para desfazer, desvincular). Um evento em `voting` ou `confirmed` só muda de status quando o jogo é adiado ou cancelado.
- **Criar o evento a partir do fixture**: o `Title` nasce como `Atlético x {adversário}`, sempre com o Atlético primeiro, mesmo fora de casa, e pode ser editado à mão. Eventos existentes podem ser vinculados depois; não há vínculo automático por horário.
- **Sync**: `POST /internal/fixtures/sync`, chamado uma vez por dia de manhã por um workflow do GitHub Actions (`fixtures.yml`), separado do cron de 15 min. Percorre, por competição, a lista de rodadas via `eventsround` e guarda só os jogos do Atlético.
  - Competições e fases em `FixtureCompetitions` (Brasileirão `4351`, rodadas 1–38; Copa do Brasil `4725` e Sudamericana `4724`, fases de grupos e mata-mata `0`, `1`–`6`, `16`, `32`, `125`, `150`, `160`, `170`, `200`). Libertadores (`4501`) fica cadastrada e desligada. Campeonato Mineiro fica de fora.
  - A temporada é o ano do relógio (`TimeProvider`); nada de ano fixo no código.
  - O adaptador espaça as chamadas e, no `429`, espera o `retry-after` e repete algumas vezes. O que já foi gravado fica: o sync salva a cada competição e uma falha numa competição não impede as outras.
- **Fronteira de I/O**: `IFootballFixtures` (Integrations/TheSportsDb) com fake nos testes, como as demais integrações. Config `TheSportsDb__ApiKey` (a chave pública de demonstração `123` não é segredo; vale a de um plano pago se um dia precisarmos) e `TheSportsDb__MinIntervalMs`.
- Entrada manual de adversário, competição e horário para jogos fica **depreciada**, mas o código continua.

## Consequências
- O calendário do Galo se mantém sozinho; remarcações chegam no dia seguinte (não é tempo real).
- Sem jogos futuros (como depois da última rodada do Brasileirão) o sync termina sem erro e sem novidade.
- Dependemos de um serviço comunitário sem contrato: lacunas ou atrasos nos dados são possíveis, e o `/admin` continua permitindo criar um jogo à mão.
- A numeração de fases das copas é da fonte e pode mudar; a identidade do jogo é o `external_id`, não a rodada.
- Um sync completo faz uns 60 pedidos espaçados e leva alguns minutos.
- Trocar de provedor (API-Football paga, por exemplo) é só trocar a implementação de `IFootballFixtures`; o `external_id` é prefixado pelo provedor.
