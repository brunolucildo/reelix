# Plano 0030 — Denúncia, bloqueio e moderação pela API

Spec: `.specs/0030-denuncia-bloqueio-e-moderacao.md` · ADR: `.adrs/0027-...md` · Runbook: `.docs/OPERATIONS.md` §8

## Fatias (verticais, testes primeiro)

| Fatia | Requisitos | Entrega | Verificação |
| ----- | ---------- | ------- | ----------- |
| B1 Domínio e dados | R1 a R4, R19 | `Report`, `Block`, `Hide` de comentário, avaliação e perfil; configurações EF, migration `AddModeration` (RLS), dono em `Boundaries` | `ModerationDomainTests` (13) |
| B2 Casos de uso e rotas | R1 a R7, R11 a R13, R20 | `Moderation` (Application), handlers, `AdminApiKeyFilter`, limites `reports-write`, `blocks-write`, `admin` | `ModerationUseCaseTests` (21) + `ModerationPostgresTests` |
| B3 Bloqueio nas superfícies, 0027, retenção | R8, R9, R14, R15 | filtros em comentários, perfil, busca, pedido, conquistas, caixa de entrada; `ModerationAccountData`; `ReportRetentionWorker` | `ModerationPostgresTests` (16), `WorkerLoopTests` |
| M1 Mobile | R10, R16, R17 | `features/moderation`, `ReportDialog`, `BlockPersonDialog`, `/blocked-people`, ações no comentário, no perfil e na avaliação | Jest (`moderation.test.tsx` 16, `social-profile` +1) |
| Q1 E2E, docs, gates | R18 | `e2e/tests/moderation.spec.ts` (3), axe da tela nova, ADR 0027, `OPERATIONS.md` §8, QA | Playwright 41/41 |

## Riscos e rollback

Aditivo: reverter o commit retira rotas e telas; a migration `AddModeration` tem `Down`. Pendências fora do código: `Admin__ApiKey` em produção, política de privacidade e termos para a loja.
