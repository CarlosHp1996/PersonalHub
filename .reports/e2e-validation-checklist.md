# Checklist de Validação End-to-End (manual)

**Por que este documento existe:** os 91 testes automatizados (44 .NET + 47
Python) rodam com mocks/in-memory e nunca precisaram de Docker — eles validam
lógica, não o sistema real rodando junto. Docker nunca esteve de pé durante o
desenvolvimento desta sessão, então o fluxo completo (Postgres + Redis +
RabbitMQ + API + bot + Telegram real) **nunca foi executado de ponta a
ponta**. Este checklist existe pra fechar essa lacuna. Marque cada item ao
validar.

## 0. Pré-requisitos

- [ ] Docker Desktop rodando (`docker ps` sem erro)
- [ ] `.env` na raiz preenchido (já existe neste repo — confirme os valores)
- [ ] `src/TelegramBot/.env` preenchido com `TELEGRAM_BOT_TOKEN` e
      `TELEGRAM_CHAT_ID` reais (já existe — confirme)
- [ ] `POSTGRES_*`, `RABBITMQ_*` no `.env` raiz consistentes entre si

## 1. Subir só a infraestrutura

```bash
docker compose up -d postgres redis rabbitmq
docker compose ps
```
- [ ] Os 3 containers aparecem como `healthy`
- [ ] `docker exec -it assistant-redis redis-cli ping` → `PONG`
- [ ] RabbitMQ UI acessível em `http://localhost:15672` (login = `RABBITMQ_USER`/`RABBITMQ_PASSWORD` do `.env`)

## 2. Rodar a API .NET localmente (fora do container, mais fácil de depurar)

```bash
cd src/AssistantAPI
dotnet run --project AssistantAPI
```
- [ ] Log mostra a migração rodando sem erro (cria as tabelas: bills, alerts,
      market_snapshots, polymarket_positions/trades/orders)
- [ ] `curl http://localhost:5000/health` → `200 { "status": "healthy" }`
- [ ] `http://localhost:5000/hangfire` abre e mostra os jobs `market-refresh`
      (1 min) e `alert-dispatcher` (30s) como *Recurring Jobs*

## 3. Testar os endpoints principais

```bash
# Bills
curl -X POST http://localhost:5000/api/bills -H "Content-Type: application/json" \
  -d '{"name":"Internet","amount":99.90,"dueDate":"2026-12-01","notes":"teste"}'
curl http://localhost:5000/api/bills

# Market (pode levar ~1s na primeira chamada — cache miss real nas APIs externas)
curl http://localhost:5000/api/market/summary

# Weather
curl http://localhost:5000/api/weather/current

# Alerts
curl -X POST http://localhost:5000/api/alerts -H "Content-Type: application/json" \
  -d "{\"message\":\"teste em 1 minuto\",\"triggerAt\":\"$(date -u -d '+1 min' +%Y-%m-%dT%H:%M:%S)Z\"}"

# Polymarket (sem tracker rodando ainda — deve degradar graciosamente)
curl http://localhost:5000/api/polymarket/portfolio
```
- [ ] `POST /api/bills` retorna 201 com o bill criado
- [ ] `GET /api/market/summary` retorna preços reais (não é mock — confirma que
      Binance/AwesomeAPI/CoinGecko estão realmente respondendo)
- [ ] `GET /api/weather/current` retorna clima real de Londrina
- [ ] `GET /api/polymarket/portfolio` retorna 200 com `openPositions: 0` e
      `wssConnected: false` (comportamento esperado sem tracker/credenciais)

## 4. Rodar o bot Python localmente

```bash
cd src/TelegramBot
./.venv/Scripts/python.exe main.py
```
- [ ] Log mostra "Telegram Bot started. Polling..." sem erro
- [ ] Log mostra o scheduler e o consumidor de alertas iniciados (`post_init`)

No Telegram, para o seu bot:
- [ ] `/start` → mensagem de boas-vindas com a lista de comandos
- [ ] `/bills` → mostra a conta criada no passo 3
- [ ] `/addbill Agua 80.00 2026-12-05` → confirma criação
- [ ] `/market` → mesma info do endpoint, formatada com emojis/setas
- [ ] `/weather` → clima de Londrina formatado
- [ ] `/reminder em 2 minutos teste de validação` → confirma agendamento
- [ ] **Aguarde ~1 minuto** (o `AlertDispatcherJob` roda a cada 30s) → o bot
      deve enviar `🔔 Lembrete: ...` automaticamente (valida .NET → RabbitMQ →
      Python de ponta a ponta — este é o fluxo que nunca foi testado ao vivo)
- [ ] `/report` → dispara o relatório matinal completo na hora (mercado,
      contas, clima, notícias — Polymarket deve aparecer como indisponível se
      sem credenciais)
- [ ] `/polymarket`, `/positions`, `/trades` → devem responder "indisponível"
      graciosamente (sem credenciais Polymarket configuradas)

## 5. (Opcional) Validar o Polymarket Tracker com credenciais reais

Só se você tiver conta/API key da Polymarket:
- [ ] Preencher `POLYMARKET_*` no `.env`
- [ ] Reiniciar o bot
- [ ] Verificar no Redis: `docker exec -it assistant-redis redis-cli get polymarket:wss:status` → `"connected"`
- [ ] `/polymarket` mostra portfólio real

## 6. (Opcional) Stack completa via Docker Compose

O `docker-compose.yml` já tem os serviços `api` e `bot` descomentados
(corrigido nesta sessão: faltava repassar `RabbitMQ__User`/`RabbitMQ__Password`
para o container da API e `TELEGRAM_CHAT_ID`/`API_SECRET_KEY`/RabbitMQ creds
para o bot). **O build dessas imagens nunca foi testado nesta sessão** — é o
próximo nível de validação:

```bash
docker compose up -d --build
docker compose ps        # api e bot também devem aparecer rodando
docker compose logs -f api
docker compose logs -f bot
curl http://localhost:5000/health
```
- [ ] Ambas as imagens buildam sem erro
- [ ] Repita os testes da seção 4 apontando pro bot rodando em container

## Encerrar

```bash
docker compose down          # mantém os volumes (dados persistem)
# docker compose down -v     # também apaga os volumes (reset total)
```
