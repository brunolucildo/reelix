# Plano — Correções de listagens, avatar de amigos, abas de Minha Lista e Próximos episódios

- **Status:** concluído (2026-11-30)
- **Slug:** correcoes-listagens-avatar-abas-e-proximos-episodios
- **Spec:** `.specs/0033-correcoes-listagens-avatar-abas-e-proximos-episodios.md`
- **Data:** 2026-11-30

## Contexto

Quatro defeitos de uso no app mobile (spec 0033 §2): "Atividade recente" em Conquistas fixa em 20 itens sem paginação; pessoas bloqueadas desenhadas todas em coluna; avatar de amigos sempre como inicial (a API não devolvia `avatarKey`); abas roláveis que não acompanham a aba selecionada; "Próximos episódios" como lista simples e limitada às 12 primeiras séries.

## Objetivo

Listagens com tamanho previsível, avatar dos amigos coerente com o feed e o perfil, aba selecionada sempre visível e "Próximos episódios" no padrão de carrossel da Home.

## Não-objetivos

Os da spec §1 (medalhas, busca de pessoas com limite, episódios da temporada, upload de avatar, push).

## Usuários e permissões

Pessoa autenticada. Nenhuma regra de acesso muda: amigos, solicitações e busca já filtram por relação, bloqueio e conta inativa; `avatarKey` vem do mesmo `ProfileCard` que já fornece o nome. Bloqueados continuam só do próprio chamador.

## Fluxos e estados

Os da spec §5. Ao trocar de página, `SectionState` mostra o skeleton e o `Pagination` desabilita as setas durante a busca.

## Requisitos

R1–R11 da spec, sem alteração.

## Contratos de dados

- `GET /api/v1/social/friends`, `GET /api/v1/social/friend-requests` e `GET /api/v1/social/users`: campo novo `avatarKey` (string ou null), aditivo.
- `GET /api/v1/blocks?page=&pageSize=`: passa de array para `{ items, page, pageSize, totalCount }`, `pageSize` 1–100 (padrão 20, `PagePolicy.Moderation`). Mudança incompatível: app e API sobem juntos (só existe o ambiente Development).

## Integrações

Nenhuma nova. Próximos episódios continua no catálogo já usado (TMDB via API), com `staleTime.catalog`.

## Decisões e premissas

- Decisão: paginar bloqueados no backend (premissa P2 da spec), seguindo o formato das listas de tracking.
- Decisão: a correção de rolagem fica no `SegmentedControl` (P4), valendo para Minha Lista e abas de temporada.
- Decisão: teto de 100 séries em Próximos episódios, a mesma query de "Comece a assistir" (cache compartilhado), sem janela de datas (P3).
- Premissa: "Hoje"/"Amanhã"/"Em N dias" contam dias de calendário locais (P5).
- Sem ADR: os campos novos são aditivos e a paginação de bloqueados repete o padrão `page`/`pageSize`/`totalCount` já usado pelas listas; a mudança de contrato está registrada em `ARCHITECTURE.md` §Moderation.

## Abordagem

1. Backend: `AvatarKey` em `SocialUser`, `FriendRequest`, `FriendItem` e respostas; testes xUnit.
2. Backend: `IBlockStore.ListByBlockerAsync` paginado, `GetBlockedPeopleUseCase` com `PagePolicy.Moderation`, handler e resposta paginada; testes.
3. Mobile: schemas Zod e `UserAvatar` com `avatarKey` em amigos, solicitações e busca; teste RNTL.
4. Mobile: `Pagination` na Atividade recente (10 por página) e em bloqueados (20 por página, volta uma página ao esvaziar); testes RNTL.
5. Mobile: `SegmentedControl` rolável revela a opção selecionada (`offsetToReveal` + `scrollTo`); teste unitário.
6. Mobile: `formatDaysUntil`, `stillUrl` no calendário, `Carousel` de stills e teto de 100 séries; testes.
7. Docs: `ARCHITECTURE.md`, `DESIGN.md`, `DESIGN_SYSTEM.md`.

## Arquivos previstos

- `backend/Reelix.Application/Social/**`, `backend/Reelix.Api/Social/Contracts/SocialResponses.cs` — avatar.
- `backend/Reelix.Application/Moderation/**`, `backend/Reelix.Infrastructure/Persistence/Moderation/BlockStore.cs`, `backend/Reelix.Api/Moderation/**` — bloqueados paginados.
- `mobile/src/features/social/**`, `mobile/src/features/moderation/**`, `mobile/src/app/blocked-people.tsx` — avatar e bloqueados.
- `mobile/src/features/gamification/**`, `mobile/src/app/gamification.tsx` — atividade recente.
- `mobile/src/components/ui/segmented-control.tsx` — abas.
- `mobile/src/features/home/**`, `mobile/src/lib/format.ts` — Próximos episódios.

## Testes

- Unitário backend: `SocialAvatarKeyTests`, `ModerationUseCaseTests` (paginação e faixa inválida).
- Unitário/componente mobile: `activity-history-section.test.tsx`, `friends-section.test.tsx`, `segmented-control.test.tsx`, `format.test.ts`, `moderation.test.tsx`, `upcoming-calendar.test.tsx`.
- Integração (Postgres/Testcontainers): `ModerationPostgresTests` lê `/blocks` paginado; goldens de caracterização de Social (spec 0016) regravados com `REELIX_RECORD_GOLDEN=1`, só acrescentando `avatarKey`. Suíte completa: 966 + 26 testes, cobertura 97,42% (piso 97%).
- Manual: os quatro fluxos da spec §5 no aparelho.

## Riscos e rollback

- Risco: APK antigo lendo `GET /blocks` como array quebra a tela de bloqueados. Só há o ambiente Development; app e API sobem juntos.
- Risco: até 100 séries multiplicam requisições de temporadas na Home; mitigado por cache. Se medir lentidão, aplicar janela de datas (P3).
- Como reverter: reverter o commit; não há migration.

## Critério de pronto

- [x] R1–R11 implementados com testes.
- [x] `dotnet build`/`dotnet test` (sem Integration) verdes.
- [x] `npm run lint`, `npx tsc --noEmit`, `npm test` e `npm audit --audit-level=high` verdes em `mobile/`.
- [ ] QA manual no aparelho (pendente com a pessoa).

## Perguntas abertas

As premissas P1–P5 da spec, nenhuma bloqueante.
