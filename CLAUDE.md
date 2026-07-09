# CLAUDE.md — Personal Hub

Guidance for Claude Code when working in this repository.

## What this is

**Personal Hub** is a personal-assistant system built as a **monorepo with two
microservices** that communicate over HTTP (Python → .NET) and RabbitMQ
(.NET → Python):

- **`src/AssistantAPI`** — .NET 8 Minimal API (EF Core + PostgreSQL, Redis cache,
  Hangfire jobs, MassTransit/RabbitMQ). Owns all data and business logic.
- **`src/TelegramBot`** — Python bot (`python-telegram-bot`, polling) that calls
  the .NET API and handles all Telegram interaction.

Infrastructure (PostgreSQL, Redis, RabbitMQ) runs via `docker-compose.yml`.

**Authoritative specs:** read [.md/ARCHITECTURE.md](.md/ARCHITECTURE.md) and
[.roadmap/ROADMAP.md](.roadmap/ROADMAP.md) before non-trivial work. This file is
the quick operational reference; those are the source of truth.

## Repo layout

```
src/AssistantAPI/            # .NET solution (AssistantAPI + AssistantAPI.Tests)
  AssistantAPI/
    Domain/                  # Entities, Enums, Interfaces
    Application/             # Services, DTOs (records), Validators
    Infrastructure/          # Data (EF, repos, migrations), Cache, ExternalApis, Jobs, Messaging
    Api/Endpoints/           # Minimal-API endpoint groups
src/TelegramBot/             # Python bot
  bot/handlers/  bot/formatters/  services/  consumers/  scheduler/  tests/
.md/                         # ARCHITECTURE.md + reference agent docs
.roadmap/                    # ROADMAP.md + per-phase task breakdowns
.claude/agents/              # Project subagents (see below)
```

## Build / test / run

**Infra (required for a live run):**
```bash
docker compose up -d          # postgres, redis, rabbitmq
```

**.NET (from `src/AssistantAPI`):**
```bash
dotnet build                                  # target: 0 warnings
dotnet test                                   # xUnit + Moq + FluentAssertions
dotnet run --project AssistantAPI             # serves on http://localhost:5000
# EF migration:
dotnet ef migrations add <Name> --output-dir Infrastructure/Data/Migrations --project AssistantAPI
```
The API auto-migrates on startup and needs Postgres up. Hangfire dashboard at
`/hangfire`, health at `/health`.

**Python (from `src/TelegramBot`, Windows venv):**
```bash
./.venv/Scripts/python.exe -m pytest tests/ -q
./.venv/Scripts/python.exe main.py            # starts the bot (needs .env + running API)
```

## Conventions

**.NET**
- **Minimal APIs, not Controllers.** Endpoints = static `MapXxxEndpoints`
  extension classes registered in `Program.cs`.
- **Result pattern** via `Results.*`; no exceptions for control flow in the API.
- Strict layering (Domain → Application → Infrastructure → Api). Repositories =
  data only; services = business logic. DTOs are `record`s.
- FluentValidation, validated in the endpoint. `AsNoTracking()` for reads.
- External APIs = typed `HttpClient` behind an `IXxxClient` interface + Polly retry.
- Cache through `ICacheService` (Redis, fail-soft); keys per ARCHITECTURE §6.
- `async`/`await` throughout — never `.Result`/`.Wait()`.

**Python**
- Handlers are `async (update, context)`; formatters are pure functions.
- HTTP only via the shared `api_client` (httpx `AsyncClient`), never `requests`.
- Config via `config.py` (`pydantic-settings`, from `.env`) — no hardcoded secrets.
- Telegram messages use `parse_mode="MarkdownV2"`; **every dynamic value must go
  through `escape_markdown()`**. Error replies are sent as plain text.
- BR number formatting (`1.234,56`). Register new commands in `main.py` and add
  them to `/help` in `start_handler.py`.

## Git workflow

- **One branch per phase**: `feat/phaseN` (e.g. `feat/phase4`).
- Conventional Commits (`feat:`, `fix:`, `chore:`, scoped like `feat(market):`).
- Never commit `.env`, `bin/`, `obj/`, `.venv/`, `__pycache__/` (already gitignored).
- Push the phase branch and open a PR into `main` (the repo owner merges PRs on
  GitHub). Do not merge to `main` directly.
- Commit/push only when asked.

## Phase completion → deliver a report

When a phase is finished, produce a short **phase report** covering: what was
built (per service), verification status (build + tests, and whether a live
run was possible), the branch/PR, and the next phase. See
[.reports/](.reports/) for prior reports.

## MCP servers & plugins

Project MCP servers are configured in [`.mcp.json`](.mcp.json) (github, postgres,
context7). Setup, prerequisites, tokens, the optional Telegram MCP and recommended
plugins are documented in [.claude/MCP-SETUP.md](.claude/MCP-SETUP.md). Secrets are
read from env vars, never committed.

## Available subagents (`.claude/agents/`)

Delegate specialized work to these when it helps:

| Agent | Use for |
|---|---|
| `dotnet-api-developer` | C# work in `src/AssistantAPI` (project conventions baked in) |
| `python-bot-developer` | Python work in `src/TelegramBot` |
| `code-review-expert` | Read-only review of a diff/component before merge |
| `qa-engineer` | Debugging, root-cause analysis, test strategy |
| `technical-solution-architect` | Designing an approach / task breakdown for a phase |
| `technical-researcher` | Researching external APIs (e.g. Polymarket, weather) |

## Status & gotchas

- **Done:** Phases 1–9 — infra, .NET Bills CRUD, Python bot foundation,
  Market & Weather aggregation, Morning Report, Alerts & RabbitMQ, Polymarket
  Tracker, Testing & Quality, CI pipeline.
- **Deferred:** rest of Phase 9 (VPS provisioning, Nginx/Certbot, CD pipeline)
  — no server yet, local-only for now.
- **Next:** Phase 10 (Final Polish — README, diagrams, portfolio readiness).
- A full end-to-end run needs Docker Desktop running (Postgres for EF/Hangfire,
  Redis for cache). If Docker is down, rely on `dotnet build`/`dotnet test` and
  `pytest`, and say so in the report.
- `AlphaVantageKey` (gold) and `OpenWeatherMapKey` are optional; without them
  those data points degrade gracefully.
- On Windows, git may warn about LF→CRLF — harmless.
