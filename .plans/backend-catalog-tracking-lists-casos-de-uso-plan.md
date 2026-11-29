# Plano — Backend: Catalog, Tracking e Lists em casos de uso

- **Status:** concluído (implementado em 2026-11-29; ver relatório do `implement-me`)
- **Slug:** backend-catalog-tracking-lists-casos-de-uso
- **Spec:** `.specs/0015-backend-catalog-tracking-lists-casos-de-uso.md`
- **Data:** 2026-11-29

## Contexto

`CatalogService`, `CatalogGenreService`, `TrackingService` e `UserListsService` concentram os 31 fluxos dos três módulos; os `*Endpoints.cs` (316, 409 e 443 linhas) repetem leitura do `sub`, `try/catch` e mapeamento. `CatalogProviderException` carrega o status HTTP; `TrackingCatalog` injeta `CatalogService`; "o título existe" tem uma variante por módulo; os `GET` criam conta. A `0013` entregou relógio, `ICurrentUser`, `Find`/`Ensure`, mapeador de erros e DI por módulo; a `0014` aplicou o padrão em Gamification e Notifications.

## Objetivo

31 casos de uso e 31 handlers 1:1; ports de até 5 operações; erro de provedor sem HTTP na Application; um port de existência do Catalog; `GET` sem criar conta; contrato HTTP intacto. Gates `G1`–`G10` da spec no valor-meta.

## Não-objetivos

Mudar URLs, parâmetros, cache ou ordem das chamadas aos provedores; mudar regras de progresso, textos, limites, rotas, JSON; migrations; mobile; migrar Ratings e Users para o port de existência (spec `0016`); mudar o fluxo de Onboarding (só o tipo injetado).

## Usuários e permissões

Sem mudança. O dono vem do `sub` validado (`ICurrentUser`); toda leitura e escrita de Tracking e Lists é por conta.

## Fluxos e estados

Contrato de erro da `0013` §5: linha 1 (400 com `ToUserMessage`), 3 (400 de parâmetro fixo), 4 (erro de provedor completo no Catalog), 5 (só `type` em `/catalog/genres`), 6 (opaco em Tracking), 8 (404 sem corpo próprio em detalhe/temporada do Catalog). Lists: 404 "Título não encontrado." e "Lista não encontrada.", 409 "A lista foi alterada.". Tracking: 404 com detalhe fixo, 409 "Episódio incompatível.".

## Requisitos

R1 a R13 da spec.

## Contratos de dados

Nenhum dado novo; sem migration (G9 vazio).

## Integrações

TMDB/OMDb: os adaptadores passam a criar `CatalogProviderException` com `Kind` (sem status); a Api traduz código → status num mapa único (`ExternalDependencyStatus`).

## Decisões e premissas

- Idioma e provedor padrão em constante nomeada (`CatalogDefaults.Language`, `CatalogDefaults.Provider`).
- Port de existência `ICatalogTitleExistence` (Catalog, `Ports/`), implementado em `Persistence/Catalog`; Ratings e Users adotam na `0016`.
- Port de temporadas por id interno `ICatalogSeriesSeasons` (Catalog), implementado por um serviço de capacidade do Catalog (`CatalogSeasonReader`) que resolve o id externo pelo port de referências; `TrackingCatalog` deixa de existir.
- Port de gêneros `ICatalogGenres` (Catalog) para o Onboarding e para o caso de uso de gêneros.
- `user_preferences` para favoritos garantida por `IUserPreferencesProvisioner` (Users), passo explícito da escrita.
- Enriquecimento de histórico e séries (provedor, id externo, temporadas conhecidas) via port de leitura do Catalog (`ICatalogReferenceReader`); as listagens paginadas de Lists continuam com o `join` em `catalog_external_references` no adaptador (uma consulta por página; mover mudaria número de consultas) — registrado como premissa na spec §11.
- Formato genérico de erro de provedor em Tracking preservado (`DependencyProblemStyle.Opaque`).

## Abordagem (fatias)

0. Batch 0: caracterização HTTP das 31 rotas — Catalog in-memory com o adaptador TMDB real sobre `HttpMessageHandler` falso; Tracking e Lists sobre PostgreSQL (Testcontainers), incluindo subject sem conta. Verde no código antigo.
1. Catalog: erros sem HTTP (`Kind`), mapa código → status na Api, ports (existência, temporadas, gêneros, leitura de referências), serviço de capacidade de referências, 6 casos de uso e handlers, DTOs, endpoints finos; provedores divididos; Onboarding com o port de gêneros.
2. Tracking: serviço puro `EpisodeAvailability`/progresso, ports segregados (leitura/escrita), 10 casos de uso e handlers, DTOs, endpoints finos.
3. Lists: ports segregados (favoritos, watchlist, listas, itens, status), port de preferências da Users, 15 casos de uso e handlers, DTOs, endpoints finos; repositório dividido.
4. Testes antigos migrados para os casos de uso sem mudar asserção; testes novos (serviço puro com relógio fixo, mapa de status).
5. Docs (`ARCHITECTURE.md` §4.5, §4.7, §6.1), ADR, gates e commit.

## Arquivos previstos

`backend/Reelix.Application/{Catalog,Tracking,Lists,Errors,Users}`, `backend/Reelix.Infrastructure/{Catalog,Persistence/Catalog,Persistence/Tracking,Persistence/Lists,Persistence/Users}` e módulos de DI, `backend/Reelix.Api/{Catalog,Tracking,Lists,Errors,Users}`, testes em `backend/Reelix.UnitTests`, `.docs/ARCHITECTURE.md`, `.adrs/`.

## Testes

Batch 0 (HTTP) antes e depois; testes de unidade migrados; `dotnet build`/`dotnet test` da solução sob o lock de infra.

## Riscos e rollback

Contrato HTTP (mitigado pelo Batch 0 e `RouteSurfaceTests`); concorrência de `PUT` (teste de 8 simultâneos); rollback = reverter o commit (sem migration).

## Critério de pronto

Batch 0 verde antes e depois; G1–G10 no valor-meta; build e testes da solução passando.

## Perguntas abertas

Nenhuma bloqueante.
