# Relatório — Fase 6: Alerts & RabbitMQ Messaging

**Branch:** `feat/phase6` (a partir da `main`) · **Data:** 2026-07-08

## Objetivo da fase
Lembretes criados via Telegram: o .NET armazena e agenda; quando vencem, um job
Hangfire publica no RabbitMQ; o bot Python consome e notifica no Telegram.

## O que foi entregue

### Backend .NET (`AssistantAPI`)
- **Domínio**: entidade `Alert` (+ `MarkAsSent`/`Cancel`), enum `AlertStatus`
  (Scheduled/Sent/Cancelled), `IAlertRepository`.
- **Infra**: `AlertRepository` (com `GetUpcomingAsync` e `GetDueAsync(now)`),
  migration `AddAlerts` (índice em Status+TriggerAt).
- **Aplicação**: `AlertService` (normaliza `TriggerAt` para UTC), DTOs, validador.
- **API**: `AlertEndpoints` — `GET/POST /api/alerts`, `DELETE /api/alerts/{id}`.
- **Mensageria**: `AlertTriggeredMessage`, `IAlertPublisher`/`AlertPublisher`
  (MassTransit `IPublishEndpoint`); MassTransit+RabbitMQ configurado no `Program.cs`.
- **Job**: `AlertDispatcherJob` (Hangfire, a cada 30s) — busca alertas vencidos,
  publica no RabbitMQ e marca como `Sent` (deixa `Scheduled` em caso de falha p/ retry).

### Bot Python (`TelegramBot`)
- **`consumers/alert_consumer.py`** — consumidor `aio_pika` com auto-reconnect (5s),
  ligado ao exchange do MassTransit; `parse_alert_message` tolera envelope do
  MassTransit e payload flat.
- **`bot/handlers/reminder_handler.py`** — comando `/reminder` com `dateparser`
  (`search_dates` para extrair a data de dentro do texto + normalização de "9h"→"9:00"),
  envia `triggerAt` em UTC e separa a mensagem da data.
- **`main.py`** — comando `/reminder` registrado e consumidor iniciado como task de
  fundo no `post_init`.

## Verificação

| Item | Resultado |
|---|---|
| Build .NET | ✅ 0 erros / 0 warnings |
| Testes .NET | ✅ 24 passando (6 novos: AlertService + AlertDispatcherJob) |
| Migration EF | ✅ `AddAlerts` gerada |
| Testes Python | ✅ 21 passando (5 novos: consumer + reminder) |
| Compile + import do bot | ✅ OK (main.py importa consumer e /reminder) |
| Fluxo end-to-end ao vivo | ⚠️ **Não executado** — Docker desligado |

## ⚠️ Ponto que exige verificação ao vivo
A interoperabilidade **MassTransit (.NET) → aio_pika (Python)** é o clássico ponto
sensível: o MassTransit publica num exchange fanout nomeado pelo tipo da mensagem e
embrulha o payload num envelope JSON (`{"message": {...}}`). O consumer já:
1. faz bind num exchange fanout com o nome-convenção do MassTransit, e
2. desembrulha o envelope (com fallback para payload flat).

Isso precisa ser confirmado com o broker rodando (`docker compose up -d`), pois o
nome exato do exchange e a topologia só podem ser validados ao vivo. Também revisar
o fuso: o handler envia UTC e o service normaliza para UTC — validar com um
`/reminder em 2 minutos teste`.

## Próxima fase
**Fase 7 — Polymarket Tracker**: tracker Python (REST + WebSocket com auto-reconnect),
tabelas/migrations, `PolymarketService`/endpoints no .NET, comandos `/polymarket`,
`/positions`, `/pnl`, `/trades` e seção no relatório matinal.
