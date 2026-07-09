# Relatório — Fase 9: CI (escopo reduzido — sem VPS)

**Branch:** `feat/phase9` (a partir da `main`) · **Data:** 2026-07-09

## Escopo ajustado
Roadmap original pede VPS + Nginx + Certbot + CD completo. Usuário pediu:
sem VPS por ora, testar tudo local primeiro. Entregue só a parte de **CI**;
deploy/Nginx/Certbot/CD ficam pendentes pra quando houver servidor.

## Entregue
- **`.github/workflows/ci.yml`** — roda em PR e push pra `main`:
  - job `dotnet`: restore/build/test em `src/AssistantAPI`
  - job `python`: `ruff check` + `pytest` em `src/TelegramBot`
  - job `compose-lint`: `docker compose config --quiet` (valida sintaxe sem precisar de daemon)

## Verificação local (espelha os jobs do CI)
| Item | Resultado |
|---|---|
| `dotnet test` | ✅ 44 passando |
| `ruff check .` | ✅ limpo |
| `pytest tests/ -v` | ✅ 47 passando |
| `docker compose config --quiet` | ✅ válido |
| CI rodando no GitHub Actions | ⚠️ não verificado — só confirma ao abrir/atualizar o PR |

## Pendente (não feito, propositalmente)
- Nginx reverse proxy (`infra/nginx/nginx.conf`)
- Certbot SSL
- `infra/scripts/deploy.sh`, `backup-db.sh`
- CD (`deploy.yml`) — build/push de imagem + deploy em VPS
- `TreatWarningsAsErrors` no `.csproj` — não ativado; ainda existe 1 warning
  benigno pré-existente (conflito de versão do `Microsoft.EntityFrameworkCore.Relational`
  entre projetos) que exigiria fixar versões de pacote pra sumir

## Próxima fase
**Fase 10 — Final Polish**: README profissional, diagrama de arquitetura,
instruções de setup. Deploy real (VPS/Nginx/Certbot/CD) fica pra quando você
tiver o servidor — nesse ponto eu retomo o restante da Fase 9.
