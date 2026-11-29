# Plano — Backend: Ratings, Social, Users e Authentication em casos de uso

- **Status:** concluído (2026-11-29; G1–G10 no valor-meta, 821 testes)
- **Slug:** backend-ratings-social-users-auth-casos-de-uso
- **Spec:** `.specs/0016-backend-ratings-social-users-auth-casos-de-uso.md`
- **Data:** 2026-11-29

## Contexto

Último passo do épico de backend. `RatingsCommentsService`, `SocialService`, `OnboardingService` e `UserProfileService` concentram 27 fluxos; `RatingsCommentsEndpoints` e `SocialEndpoints` (347 e 366 linhas) repetem leitura do `sub`, `try/catch` e mapeamento de erro; repositórios decidem regra (visibilidade de comentário, nome de exibição, descoberta, janelas de consentimento do feed, evento social). O script `dbsets-by-module.mjs` mede 19 pares módulo → DbSet de outro módulo (36 referências; a `0015` já tirou parte). `ReelixDbContext` tem 8 configurações inline. A `0013` entregou relógio, `ICurrentUser`, `Find`/`Ensure`, mapeador de erros; a `0014` e a `0015` aplicaram o padrão nos outros módulos.

## Objetivo

27 casos de uso + 1 do worker e 27 handlers 1:1; Domain fora dos contratos; políticas de §4.1 testáveis sem banco; nenhum repositório lendo DbSet alheio (só E1); `ReelixDbContext` ≤ 130 linhas; `GET /onboarding` e `GET /profile` sem gravar; contrato HTTP intacto. Gates G1–G10 da spec no valor-meta.

## Não-objetivos

Mudar rotas, status, JSON, textos, limites, cursor, regras de privacidade e consentimento; migrations e snapshot; mobile; reativar IA de spoilers; corrigir defeitos de produto encontrados (registrados como achados).

## Usuários e permissões

Sem mudança. Dono vem do `sub` (`ICurrentUser`); recurso de outra conta continua 404 (nunca 403).

## Fluxos e estados

Erros por rota, iguais aos de hoje: Ratings 400 "Solicitação inválida." / "Tipo de conteúdo inválido." e 404 "Conteúdo não encontrado."; Social 400 "Busca inválida." / "Solicitação inválida." / "Paginação inválida." / "Cursor inválido." / "Direção inválida.", 404 sem corpo próprio, 409 com os 4 títulos; Onboarding 400 "Preferências de onboarding inválidas." e provedor com `type`; Profile 400 "Perfil inválido.". Rotas que hoje deixam `ArgumentException` escapar (500) continuam sem o filtro de erros, para preservar o status (achado registrado).

## Requisitos

R1 a R11 da spec.

## Contratos de dados

Nenhum dado novo; sem migration (G8 `git diff` vazio em `Migrations/`).

## Integrações

OpenAI (classificador de spoilers): o adaptador traduz `HttpRequestException`, `JsonException` e timeout para `CommentClassificationFailedException` (erro de aplicação); o caso de uso do worker o captura e chama `FailModeration` com os mesmos parâmetros.

## Decisões e premissas

- Mesmo padrão da `0015`: `UseCases/<Fluxo>/` com `Command|Query`, `Result` e `UseCase`; `Api/<Modulo>/Handlers` e `Contracts`; erros pelo filtro `WithApplicationProblems` com `ApplicationProblemOptions` por rota.
- Leituras sem conta (`Find` nulo) devolvem o mesmo que uma conta nova devolveria (medido no Batch 0); escritas usam `Ensure`.
- Leituras cruzadas por port do dono; leituras que precisam de snapshot consistente (`RepeatableRead`) compõem ports no mesmo `DbContext` com escopo, dentro da transação.
- O feed por fontes separadas ordena por `(data desc, id desc)` com o desempate na ordem de `uuid` do PostgreSQL (comparação ordinal do texto do GUID), igual ao `ORDER BY` de hoje.
- Premissas da §11 da spec mantidas (E1, E2, trava de conta como port do Authentication).

## Abordagem

Fatias: S0 Batch 0 (golden `Golden/0016`, rate limits, enum, concorrência, subject novo, moderação) verde no código antigo → S1 políticas e ports compartilhados → S2 Ratings → S3 Social → S4 Users e Authentication → S5 fronteiras de Gamification, Notifications e Lists + `ReelixDbContext` → S6 docs, ADR, gates.

## Arquivos previstos

`backend/Reelix.Application/{Ratings,Social,Users,Authentication}/**`, `backend/Reelix.Api/{Ratings,Social,Users,Authentication}/**`, `backend/Reelix.Infrastructure/Persistence/**` (exceto `Migrations/`), `backend/Reelix.Domain/{Users,Ratings,Social}/**` (políticas), `backend/Reelix.UnitTests/**`, `.claude/skills/refactor-slices/scripts/dbsets-by-module.mjs`, `.docs/*`, `.adrs/0012-*`.

## Testes

Batch 0 de caracterização HTTP sobre PostgreSQL (Testcontainers) gravado antes de mover código; testes unitários das políticas sem `DbContext`; testes existentes migrados dos services para os casos de uso sem mudar asserções; `RouteSurfaceTests`, `*PersistenceModelTests` e `*MigrationTests` sem mudança.

## Riscos e rollback

Privacidade (visibilidade, consentimento, feed) e contrato JSON: cobertos pelo Batch 0. Rollback: reverter o commit; sem migration.

## Critério de pronto

`dotnet build` e `dotnet test` verdes; G1–G10 no valor-meta; docs e ADR atualizados; commit e push.

## Perguntas abertas

As da §11 da spec, com as premissas adotadas.
