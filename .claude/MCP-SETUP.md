# MCP & Plugins — Setup

Project-scoped MCP servers live in [`.mcp.json`](../.mcp.json). Claude Code loads
them automatically. Each needs a one-time prerequisite and (for some) a token.
Secrets are **never** committed — they are read from environment variables.

## Configured servers (`.mcp.json`)

### 1. `github` — PRs, issues, Actions/CI  ⭐ high value
Runs the official GitHub MCP server via Docker (fills the gap of no local `gh` CLI).
- **Prereq:** Docker Desktop running.
- **Token:** create a GitHub PAT (scopes: `repo`, `workflow`, `read:org`) and export it:
  ```bash
  # PowerShell:  $env:GITHUB_PERSONAL_ACCESS_TOKEN = "ghp_xxx"
  # bash:        export GITHUB_PERSONAL_ACCESS_TOKEN=ghp_xxx
  ```
- **Alternative (no Docker):** use the hosted remote server instead — replace the
  `github` block with `{ "type": "http", "url": "https://api.githubcopilot.com/mcp/" }`
  (authenticates via OAuth on first use).

### 2. `postgres` — schema inspection & read-only queries
Runs [crystaldba/postgres-mcp](https://github.com/crystaldba/postgres-mcp) in
`--access-mode=restricted` (read-only) against the local dev database.
- **Prereq:** [`uv`](https://docs.astral.sh/uv/) installed (provides `uvx`).
  Alternative: `pipx install postgres-mcp` and change `command` to `postgres-mcp`.
- **Connection:** defaults to `postgresql://postgres:postgres@localhost:5432/personalhub`
  (matches `appsettings.Development.json`). Override with `PERSONALHUB_DB_URI`.

### 3. `context7` — up-to-date library docs
Runs [Context7](https://github.com/upstash/context7) for current docs of .NET,
EF Core, python-telegram-bot, MassTransit, etc.
- **Prereq:** Node.js (for `npx`). Keyless (optional Upstash API key for higher limits).

## Optional add-on (not in `.mcp.json` by default)

### Telegram Bot API MCP — test bot messages during development
[shekelstrong/telegram-bot-api-mcp](https://github.com/shekelstrong/telegram-bot-api-mcp)
lets Claude send/test Telegram messages directly (handy for validating the
morning-report formatting without running the whole bot). It is **unofficial** —
review the repo and confirm the install method before adding. Then add to `.mcp.json`:
```json
"telegram-bot-api": {
  "command": "telegram-bot-api-mcp",
  "env": { "TELEGRAM_BOT_TOKEN": "${TELEGRAM_BOT_TOKEN}" }
}
```

## Recommended plugins (install with `/plugin` in an interactive terminal)

From the official marketplace (`anthropics/claude-plugins-official`):
- **`commit-commands`** — commit / push / open-PR workflow (fits the branch-per-phase flow).
- **`code-review`** — multi-agent PR review.
- **`coderabbit`** / **`aikido`** — static analysis & security scanners (Phase 8/9).

```
/plugin marketplace add anthropics/claude-plugins-official   # usually preloaded
/plugin install commit-commands
/plugin install code-review
```

## Security note
Only vendor-maintained or high-adoption servers are configured here. Never paste
tokens into an untrusted MCP server. Tokens stay in env vars, never in git.
