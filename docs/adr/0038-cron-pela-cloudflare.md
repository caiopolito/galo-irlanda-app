# 0038. Tarefas periódicas pelo Cron Trigger da Cloudflare

- Status: Aceito
- Data: 2026-12-05

## Contexto
O [ADR 0018](0018-deploy-producao.md) chamava o `POST /internal/cron/tick` a cada 15 minutos por um workflow agendado do GitHub Actions. Na prática o GitHub atrasa e pula execuções: entre 3 e 4 de dezembro de 2026 houve só quatro, com intervalos de 8 a 25 horas. Links de acesso e sessões vencidos, arquivos de fotos excluídas e registros expirados ficavam esperando.

## Decisão
- Um **Worker próprio** (`apps/cron`, `galo-irlanda-cron`), sem endereço público, com **Cron Trigger de hora em hora**, chama o tick. Separado do site para o agendamento não depender da publicação do front.
- Publicado pelo `deploy.yml` depois da API; o `INTERNAL_SECRET` é o mesmo segredo do GitHub, gravado no Worker a cada deploy.
- Uma hora, e não quinze minutos: nada ali é urgente e a máquina do Fly e o Neon dormem mais.
- O workflow `cron.yml` fica só para disparo à mão. Jogos (`fixtures.yml`, [ADR 0023](0023-espn-buscada-pelo-workflow.md)) e backup continuam no GitHub: uma vez por dia, atraso não atrapalha.

## Consequências
- Substitui o item do cron do ADR 0018; o resto dele continua valendo.
- Falha do tick aparece na Cloudflare (Workers → `galo-irlanda-cron` → Logs) e não manda e-mail; erro dentro da API chega pelo Sentry e API fora do ar pelo UptimeRobot.
- Limpezas podem esperar até uma hora.
