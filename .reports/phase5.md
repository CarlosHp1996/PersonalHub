# Relatório — Fase 5: Morning Report

**Branch:** `feat/phase5` (a partir de `feat/phase4`) · **Data:** 2026-07-08

## Objetivo da fase
Relatório matinal automático enviado no Telegram às 07:00 BRT, reunindo mercados,
contas, clima e notícias — com o comando `/report` para disparo imediato.

## O que foi entregue (bot Python)
- **`services/news_digest.py`** — `get_top_news()` com GNews e fallback para
  NewsAPI; retorna `[]` (nunca quebra) se nenhuma chave estiver configurada.
- **`bot/formatters/report_formatter.py`** — `build_report(market, bills, weather,
  news)` compõe a mensagem MarkdownV2 reutilizando `format_market`/`format_weather`;
  cada seção degrada para "Indisponível" se o dado faltar ou vier como exceção.
- **`services/morning_report.py`** — `generate_and_send(bot, chat_id)` busca as 4
  fontes concorrentemente com `asyncio.gather(return_exceptions=True)`.
- **`scheduler/jobs.py`** — `setup_scheduler(bot)` com APScheduler + `CronTrigger`
  (07:00, timezone America/Sao_Paulo).
- **`bot/handlers/report_handler.py`** — comando `/report` (disparo sob demanda).
- **`main.py`** — scheduler iniciado via `post_init` (dentro do loop do PTB) e
  comando `/report` registrado. `/help` já listava `/report`.

## Verificação

| Item | Resultado |
|---|---|
| Testes Python | ✅ 16 passando (6 novos: 4 report_formatter + 2 morning_report) |
| Compile Python | ✅ OK (todos os arquivos novos + main.py) |
| APScheduler | ✅ 3.10.4 disponível no venv |
| Smoke do scheduler | ✅ job `morning_report` registrado em `cron[hour='7', minute='0']` |
| Run end-to-end ao vivo | ⚠️ Não executado — Docker desligado (precisa de API + Postgres/Redis + tokens reais de GNews/Telegram) |

## Observações
- Sem `GNEWS_API_KEY`/`NEWSAPI_KEY`, a seção de notícias mostra "Indisponível"
  (o resto do relatório continua funcionando).
- Polymarket **não** entra no relatório ainda — isso é da Fase 7 (item 7.5).
- Nenhuma dependência nova (APScheduler/dateparser já estavam no requirements).

## Próxima fase
**Fase 6 — Alerts & RabbitMQ**: entidade `Alert` + endpoints no .NET, publisher
MassTransit, `AlertDispatcherJob` (Hangfire), consumer Python (`aio_pika`) e
comando `/reminder` com `dateparser`.
