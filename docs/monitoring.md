# Monitoramento

Decisão: [ADR 0007](adr/0007-hospedagem-cloudflare-fly.md). Feito: erros da API no Sentry e checagem de site no ar. Falta: erros do site (navegador e Workers), OpenTelemetry/Grafana e alerta de cobrança do Fly.

## Erros da API (Sentry)

Vai para o Sentry toda exceção não tratada e todo `LogError` (webhook do Stripe, preços, Turnstile, e-mail que não saiu: cota do Resend esgotada aparece aqui como "Não foi possível enviar o e-mail"). Avisos (`LogWarning`), como falha do Google ou do Apple Wallet, ficam só no `fly logs`. Código: `Common/Observability/ErrorTracking.cs`.

**O que não sai da API:** pessoa, IP, endereço, cabeçalhos, cookies e corpo do pedido, logs anteriores ao erro; e-mails e tokens longos são apagados das mensagens. Os testes (`ErrorTrackingTests`) conferem o que seria enviado. Mensagem de erro nova não deve levar nome nem telefone: isso o filtro não reconhece.

### Configuração (uma vez)
1. [sentry.io](https://sentry.io) → criar conta no plano **Developer** (grátis: 5 mil erros/mês, 1 usuário, alerta por e-mail), com **Data Storage Location: European Union**. A região não muda depois.
2. Criar um projeto **ASP.NET Core** (`galo-irlanda-api`) e copiar o **DSN**.
3. No projeto → **Settings → Security & Privacy**: ligar *Data Scrubber* e *Prevent Storing of IP Addresses*.
4. `Sentry__Dsn=<dsn>` no `apps/api/.env.production` → `fly secrets set` ([deploy](deploy.md)). Sem DSN, fica desligado (é o normal em desenvolvimento).

## Site no ar (UptimeRobot)

Conta gratuita em [uptimerobot.com](https://uptimerobot.com), dois monitores **HTTP(s)** com alerta por e-mail, a cada **12 horas** (o plano grátis usa `HEAD`):

| Monitor | Endereço | O que cobre |
|---|---|---|
| Site | `https://galoirlanda.com/` | Cloudflare Workers |
| API e banco | `https://api.galoirlanda.com/health/ready` | Fly.io e Neon (`GetReadiness`: 503 sem banco) |

O intervalo é longo de propósito: a máquina do Fly e o Neon continuam dormindo, e uma torcida não precisa de aviso em minutos.

## Tarefas periódicas
O Worker `galo-irlanda-cron` ([ADR 0038](adr/0038-cron-pela-cloudflare.md)) chama a API de hora em hora. Falha dele **não manda e-mail**: confira em Cloudflare → Workers → `galo-irlanda-cron` → Logs.
