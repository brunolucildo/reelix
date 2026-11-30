# Plano 0029 — App pronto para release Android

Spec: `.specs/0029-app-pronto-para-release-android.md` · ADR: `.adrs/0026-...md`

## Fatias (verticais, testes primeiro)

| Fatia | Requisitos | Entrega | Verificação |
| ----- | ---------- | ------- | ----------- |
| L1 Lista de destinos | R3, R4 | `lib/deep-links.ts`, `app/+native-intent.tsx` | Jest (37 casos) |
| L2 Destino pendente | R7 | `features/links/hooks/use-pending-destination.ts` ligado em `RootNavigator` | Jest (7 casos) |
| L3 Notificações | R8 | `use-open-notification.ts` pelo resolvedor | Jest (10 casos) |
| L4 Callback de e-mail | R1, R2 | `error_code`, "Pedir novo link", URL malformada | Jest (9 casos, tela sem teste antes) |
| L5 Perfil por link | R5 | 404 → "Perfil indisponível", `isSelf` → Perfil | Jest (5) + E2E |
| L6 Convite | R6 | `InviteFriends`, `share-invite`, `invite.ts` | Jest (6) + E2E |
| L7 Release | R10, R11, R12, R13 | `eas.json` `production-apk`, testes de configuração, `OPERATIONS.md`, checklist em `QA.md` | Jest (8) |
| L8 E2E e docs | R14 | `e2e/tests/links.spec.ts`, ADR 0026, docs | Playwright |

R9 (backend aceitar título e perfil em `UserNotification`) fica de fora: nenhum evento gera esses links hoje.

## Riscos e rollback

Mudança só no app (e docs/EAS); reverter o commit restaura o comportamento anterior. Pendências fora do código: Supabase de produção, build do APK e checklist no Samsung (`QA.md` §5.5.1).
