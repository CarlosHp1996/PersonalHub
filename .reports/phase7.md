# Relatório — Fase 7: Polymarket Tracker

**Branch:** `feat/phase7` (a partir da `main`) · **Data:** 2026-07-09

## Objetivo da fase
Rastrear o portfólio Polymarket (posições, PnL, negociações) via REST + WebSocket
no bot Python, persistir em Postgres, cachear em Redis, expor no .NET, e incluir
no relatório matinal — **com degradação graciosa quando não há credenciais**.

## O que foi entregue

### Backend .NET (`AssistantAPI`)
- **Domínio**: `PolymarketPosition`, `PolymarketTrade`, `PolymarketOrder` — mapeadas
  explicitamente para tabelas/colunas **snake_case** (`polymarket_positions`,
  `polymarket_trades`, `polymarket_orders`) via Fluent API, pois essas tabelas são
  escritas diretamente pelo Python (SQL bruto via `asyncpg`), não pelo EF Core.
- **Migration** `AddPolymarketTables` gerada e verificada (nomes conferidos).
- **`PolymarketRepository`** — lê posições fechadas, trades recentes e ordens abertas.
- **`PolymarketService`** — portfólio e posições abertas vêm do **Redis** (cache
  que o Python escreve); histórico (fechadas/trades/orders) vem do **Postgres**.
  Calcula PnL não realizado das posições fechadas. **Degrada graciosamente**: sem
  dado no cache, retorna portfólio zerado com `updatedAt: null` (sinal explícito de
  "sem dados ainda", distinto de "zero real").
- **Endpoints**: `GET /api/polymarket/{portfolio,positions,positions/closed,trades,orders}`.

### Bot Python (`TelegramBot`)
- **`services/polymarket_tracker.py`** — `PolymarketTracker`:
  - `is_configured()` — único interruptor de degradação: só roda com as 4
    credenciais (`API_KEY`, `API_SECRET`, `API_PASSPHRASE`, `WALLET_ADDRESS`)
    presentes; caso contrário, `start()` loga aviso e retorna sem crashar.
  - REST polling (60s) + WebSocket User Channel com auto-reconnect (backoff
    5s→10s→20s→60s) e heartbeat a cada 10s, conforme ARCHITECTURE.md §10.
  - `build_portfolio_summary`/`build_position_cache_entry` — funções puras que
    moldam o payload em camelCase (compatível com o `System.Text.Json` do .NET),
    testadas isoladamente dos loops de I/O.
  - Persistência em Postgres é *best-effort*: se o pool falhar ao conectar, o
    tracker segue funcionando só com cache Redis (sem crashar o bot).
- **`bot/formatters/polymarket_formatter.py`** — `format_portfolio`, `format_pnl`,
  `format_positions`, `format_trades`; todos mostram **"Indisponível"** quando o
  campo `updatedAt`/lista vazia sinaliza ausência de dados.
- **`bot/handlers/polymarket_handler.py`** — comandos `/polymarket`, `/positions`,
  `/pnl`, `/trades`.
- **Relatório matinal**: `report_formatter.build_report` ganhou a seção Polymarket
  (via `format_portfolio`); `morning_report.py` busca `/api/polymarket/portfolio`
  concorrentemente com os demais.
- **`main.py`**: tracker sempre instanciado e iniciado como task de fundo — quando
  não configurado, a task só loga e retorna (nunca falha o boot do bot).
- **Dependência nova**: `asyncpg==0.31.0` (0.29 não tinha wheel para Python 3.13;
  ajustado no `requirements.txt`).

## Verificação

| Item | Resultado |
|---|---|
| Build .NET | ✅ 0 erros (1 warning pré-existente, EF version conflict) |
| Testes .NET | ✅ **28 passando** (4 novos: `PolymarketServiceTests`) |
| Migration EF | ✅ `AddPolymarketTables` — nomes snake_case confirmados |
| Testes Python | ✅ **43 passando** (17 novos: tracker + formatter + ajustes no report/morning) |
| Compile + import do bot | ✅ OK — `is_configured()` retorna `False` sem credenciais (confirmado) |
| Fluxo end-to-end ao vivo | ⚠️ **Não executado** — Docker desligado e sem credenciais reais da Polymarket |

## Degradação graciosa (conforme pedido)
Sem `POLYMARKET_*` no `.env`:
- O tracker **nunca inicia** os loops REST/WSS (loga aviso, retorna).
- Redis/Postgres nunca recebem dados do Polymarket.
- `.NET` retorna portfólio zerado com `updatedAt: null`.
- Bot: `/polymarket`, `/pnl` → "🎯 *Polymarket*\n_Indisponível — tracker não
  configurado ou sem dados ainda_"; `/positions`, `/trades` → "_Indisponível_".
- Relatório matinal mostra a seção Polymarket como indisponível, sem quebrar o
  restante do relatório — mesmo padrão já usado para ouro (AlphaVantage) e clima
  (OpenWeatherMap) nas fases anteriores.

## Pontos que exigem validação ao vivo (quando houver credenciais/Docker)
1. **Shape exato da resposta REST da Polymarket** (`/positions`, `/value-of-positions`)
   — os nomes de campo usados (`market`, `title`, `curPrice`, `cashPnl` etc.) foram
   inferidos do padrão documentado em ARCHITECTURE.md §10; a API real pode usar
   nomes ligeiramente diferentes e precisa ser conferida assim que houver uma
   API key da Polymarket.
2. Autenticação e eventos reais do **WebSocket User Channel** (mensagens `order`/
   `trade`) — testado apenas com mocks.
3. Conexão `asyncpg` contra o Postgres real (Docker) e as queries de upsert.

## Próxima fase
**Fase 8 — Testing & Quality**: testes de integração .NET (`WebApplicationFactory`),
aumento de cobertura, e verificação de qualidade em ambos os serviços.
