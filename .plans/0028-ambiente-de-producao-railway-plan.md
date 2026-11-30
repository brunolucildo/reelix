# Plano 0028 — Primeiro ambiente de produção (Railway + Supabase)

Spec: `.specs/0028-ambiente-de-producao-railway.md` · ADR: `.adrs/0025-...md` · Runbook: `.docs/OPERATIONS.md`

## Fatias (verticais, testes primeiro)

| Fatia | Requisitos | Entrega | Verificação |
| ----- | ---------- | ------- | ----------- |
| P1 Configuração de produção | R2, R7 | `ProductionConfiguration` + chamada em `Program` | `ProductionHostTests` (parametrizado por chave) |
| P2 Saúde, proxy, logs, versão | R3, R8, R9, R10, R13 | `/health/*`, `DatabaseHealthCheck`, `ForwardedHeaders`, `RequestLoggingMiddleware`, `X-Reelix-Version` | `ProductionHostTests` + `HealthReady` integração |
| P3 Imagem | R1, R5 | `backend/Dockerfile`, `.dockerignore`, `railway.json` | `docker run` local: live 200, ready 503/200, usuário `app`, SIGTERM; CI constrói a imagem |
| P4 Migrations e deploy | R4, R6, R13 | Job `deploy`, bundle `dotnet-ef`, `scripts/smoke-production.sh` | Bundle aplicado 2x em PostgreSQL 17 (11 migrations); smoke local |
| P5 Docs | R11, R12, R14 | ADR 0025, `OPERATIONS.md`, ARCHITECTURE/DEVELOPMENT/QA/AGENTS | Revisão |

## Riscos e rollback do trabalho

Tudo é aditivo e o deploy fica desligado sem `DEPLOY_ENABLED`; reverter = reverter o commit. Pendências fora do código: contas e segredos (runbook §2), exercício de rollback e restauração (runbook §4 e §6).
