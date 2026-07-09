# Personal Hub

> A personal assistant system that runs as a two-microservice monorepo,
> delivering a daily morning report via Telegram with financial markets,
> bills, weather, reminders, and a Polymarket portfolio tracker.

## Architecture

```mermaid
graph TD
    TG[Telegram] --> BOT[Python Bot]
    BOT -->|HTTP| API[.NET 8 API]
    API --> PG[(PostgreSQL)]
    API --> RD[(Redis)]
    API -->|MassTransit| RMQ[RabbitMQ]
    RMQ -->|aio_pika| BOT
    API --> EXT["External APIs\nBinance, AwesomeAPI, CoinGecko\nAlphaVantage, Open-Meteo, OpenWeatherMap\nGNews / NewsAPI"]
    BOT --> PM["Polymarket Tracker\nWSS + REST"]
    PM --> PG
    PM --> RD
```

**Communication:** Python calls .NET synchronously over HTTP for data (bills,
market, weather, Polymarket). .NET publishes to RabbitMQ when an alert is due;
Python consumes it and notifies Telegram. The Polymarket tracker runs inside
the Python service and writes directly to Postgres/Redis, which the .NET API
then reads.

See [.md/ARCHITECTURE.md](.md/ARCHITECTURE.md) for the full specification.

## Tech Stack

**Backend — `src/AssistantAPI` (.NET 8)**
Minimal API, EF Core + PostgreSQL, Redis cache, RabbitMQ via MassTransit,
Hangfire recurring jobs, Serilog, FluentValidation, Polly retries.

**Bot — `src/TelegramBot` (Python 3.12)**
python-telegram-bot (polling), httpx (async), websockets, aio_pika,
APScheduler, dateparser, Pydantic / pydantic-settings.

**Infrastructure**
Docker Compose (Postgres, Redis, RabbitMQ), GitHub Actions CI.
VPS deploy (Nginx + Certbot + CD) is planned but not yet provisioned — see
[Roadmap status](#roadmap-status).

## Features

- 📊 Daily morning report at 07:00 BRT — markets, bills, weather, news
- 💸 Bill management with due-date tracking and overdue detection
- 🔔 Natural-language reminders via Telegram (`/reminder amanhã 9h ...`)
- 🎯 Polymarket portfolio tracker — REST polling + WebSocket, with graceful
  degradation to "unavailable" when no credentials are configured
- 📡 Market data: BTC/ETH/SOL, USD/BRL, EUR/BRL, Gold
- 🌤️ Weather aggregation (Open-Meteo primary, OpenWeatherMap fallback)
- 🐰 Async messaging with RabbitMQ (MassTransit ↔ aio_pika)
- ⚡ Redis caching with per-key TTLs, fail-soft on cache outage
- ✅ 44 .NET tests (unit + `WebApplicationFactory` integration) and 47 Python
  tests (unit + `respx` integration), both enforced in CI

## Running Locally

### Prerequisites
- Docker Desktop
- .NET SDK 8
- Python 3.12

### Setup

```bash
git clone https://github.com/CarlosHp1996/PersonalHub.git
cd PersonalHub
cp .env.example .env
# fill in .env with your API keys and tokens (see .env.example for the full list)

docker compose up -d                     # Postgres, Redis, RabbitMQ
cd src/AssistantAPI && dotnet run --project AssistantAPI   # .NET API on :5000
cd src/TelegramBot && python main.py     # Telegram bot (needs the API running)
```

The API auto-migrates on startup. Hangfire dashboard: `http://localhost:5000/hangfire`.
Health check: `http://localhost:5000/health`.

## Running Tests

```bash
# .NET — 44 tests (unit + integration, no external services required)
cd src/AssistantAPI && dotnet test

# Python — 47 tests (unit + integration, mocked HTTP via respx)
cd src/TelegramBot && pytest tests/ -v
```

Both suites also run on every push/PR via [GitHub Actions](.github/workflows/ci.yml).

## Roadmap status

Phases 1–9 are complete (infra, Bills CRUD, Python bot, market/weather,
morning report, alerts/RabbitMQ, Polymarket tracker, testing & quality, CI).
VPS provisioning, Nginx/Certbot and the CD pipeline (rest of Phase 9) are
intentionally deferred until a server is available — see
[.roadmap/ROADMAP.md](.roadmap/ROADMAP.md) for the full plan and
[.reports/](.reports/) for a report per completed phase.

## Contributing

This is a personal project — see [CONTRIBUTING.md](CONTRIBUTING.md) if you'd
like to open an issue or suggestion.
