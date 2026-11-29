# Plano — Testes do backend: arquitetura, cobertura e host de E2E

- **Status:** concluído (2026-11-29; 873 testes, arquitetura com allowlist vazia, cobertura 97,24% com piso 97%)
- **Slug:** 0021-testes-backend-arquitetura-e-cobertura
- **Spec:** `.specs/0021-testes-backend-arquitetura-e-cobertura.md`
- **Data:** 2026-11-29

## Contexto

A spec foi escrita em 2026-11-19 sobre 202 testes. Depois das specs `0013` a `0016`, a linha de base medida hoje (commit `e26504a`, Docker ativo) é outra:

| Medida | Spec (2026-11-19) | Hoje |
| --- | --- | --- |
| Testes xUnit | 202 (10 com Docker) | 821, todos verdes (165 com Docker, em 18 classes/coleções) |
| Cobertura de linhas sem `Migrations` | 62,6% | 95,1% (Api 90,1%, Application 99,3%, Domain 95,3%, Infrastructure 94,8%) |
| Relógio | 0 `TimeProvider` | `TimeProvider` injetado (`0013`); testes usam `FixedTimeProvider` próprio; 5 `UtcNow` fora de JWT |
| Repositório falso de conta | 6 cópias | 9 arquivos implementam `IUserAccountRepository` |
| Geração de chave RSA de teste | 3 | 4 (`AuthenticationApiFactory` 2, `PostgresAuthorizationApiFactory`, `CharacterizationApiFactory`) |
| Lacunas da R11 | 9 tipos sem teste | Os tipos de Application estão cobertos; `CommentModerationWorker` 46% e `NotificationDeliveryWorker` 57% (loop, cancelamento e falha de ciclo sem teste) |
| URLs de provedor | fixas | fixas em `CatalogInfrastructureModule`, `NotificationsInfrastructureModule`, `RatingsInfrastructureModule` |

## Objetivo

Regras de arquitetura verificadas por máquina; unidade separada de integração; suporte de teste compartilhado; piso de cobertura no CI; testes dos workers; URLs de provedor configuráveis com trava em produção; host de E2E com banco em contêiner, JWT HS256 e catálogo determinístico para a `0023`.

## Não-objetivos

Mudar comportamento de produção além da R12; refatorar código de produção para passar regras (o que violar vai para a allowlist com dono); testes do mobile (`0022`) e Playwright (`0023`); contrato OpenAPI, analisadores, mutation testing.

## Usuários e permissões

Sem mudança no produto. O host de E2E só sobe em `Development`, só aceita a connection string do próprio contêiner e não fala com hosts externos.

## Fluxos e estados

Os da spec §5. Falhas nomeiam o motivo: tipo e regra (arquitetura), entrada obsoleta (allowlist), valor atual × piso (cobertura), host proibido em `Production` (R12), Docker ausente (host E2E).

## Requisitos

R1 a R16 da spec. Ajustes por causa da linha de base nova (premissas, ver "Decisões"): R6 e o AC de contagem passam a "todos os testes que não usam Docker" (hoje 656) e "os 165 de integração"; R9 é atendida com o `FixedTimeProvider` existente.

## Contratos de dados

Nenhum dado de produção novo; sem migration. Contrato novo para a `0023`: host `backend/Reelix.E2EHost` com `GET /e2e/ready` e o catálogo do stub (R14: `900001`, `900002`, `900101`).

## Integrações

TMDB, OMDb, Expo Push e OpenAI ganham `BaseUrl` configurável (defaults atuais). Em qualquer ambiente que não seja `Development` ou `Testing`, `BaseUrl` diferente do default reprova a partida (`ValidateOnStart`).

## Decisões e premissas

- **Biblioteca de arquitetura: Mono.Cecil 0.11.6** (MIT, publicada em 2024-10-02, `netstandard2.0`) num analisador próprio pequeno. Lê dependências por tipo (assinaturas, atributos e operandos de IL), o que cobre a regra de `UtcNow` (chamada, não tipo). NetArchTest.Rules 1.3.2 (2021, também sobre Cecil) não expressa IL por regra; ArchUnitNET é mais pesado e muda o estilo dos testes. ADR novo (complementa o 0009).
- **Exceções permanentes ≠ allowlist temporária.** E1 (Notifications lê o outbox `social_events` de Social, ADR 0007) é contrato, não dívida: fica numa lista de exceções aceitas citando o ADR. A allowlist temporária (R4) começa vazia se a medição não achar violação fora de E1.
- **"Entidade" de um módulo** = tipo usado como `DbSet<T>` no `ReelixDbContext`, cujo módulo é o segmento de namespace `Reelix.Domain.<Módulo>`; **"repositório"** = tipo com sufixo `Repository` no namespace do módulo. Ports públicos do dono (perfil, amizades, catálogo...) são permitidos, como manda o ARCHITECTURE §4.2.
- **Relógio (R9):** mantém o `FixedTimeProvider` da `0013` (que proibiu pacote novo para isso) em vez de `Microsoft.Extensions.TimeProvider.Testing`; o AC vira "só JWT usa `UtcNow`".
- **Suporte compartilhado:** `backend/Reelix.TestSupport` (biblioteca sem xUnit) com `TestJwt`, porque o host E2E também o usa; o `FakeUserAccountRepository` e as fábricas ficam em `Reelix.UnitTests/Support/`.
- **Piso de cobertura:** `coverlet.collector` (já instalado) com `coverage.runsettings` (exclui `Migrations` e código gerado do OpenAPI) e um script `scripts/coverage-gate.py` (Python do runner, sem dependência) que soma o Cobertura, publica o resumo por assembly e reprova abaixo do piso. Piso = medição arredondada para baixo.
- **Host E2E:** `WebApplicationFactory<Program>` com `UseKestrel` (existe no 10.0.13), `Program` real em `Development`, `PostConfigure<JwtBearerOptions>` para HS256 sem `Authority` (nada muda em `Program.cs`), workers desligados, catálogo trocado pelo stub, Testcontainers `postgres:17-alpine`.

## Abordagem (fatias)

1. **Suporte e Trait** (R6, R7, R8, R9): `Reelix.TestSupport` com `TestJwt`; fábricas e fixtures em arquivos próprios; `FakeUserAccountRepository` único; `[Trait("Category","Integration")]` nos testes com Docker; `UtcNow` só em JWT.
2. **Arquitetura** (R1 a R5): `Reelix.ArchitectureTests` com Cecil, uma classe de teste por regra, testes negativos sobre tipos-sonda, allowlist com teste de obsolescência.
3. **Cobertura e workers** (R10, R11): testes dos três workers; `coverage.runsettings`; `scripts/coverage-gate.py`; piso medido.
4. **URLs e host E2E** (R12, R13, R14): opções `BaseUrl` com validação; `Reelix.E2EHost` com stub de catálogo e `/e2e/ready`.
5. **CI, docs e ADR** (R15, R16, R5): job `backend` em passos; `TESTING.md`, `QA.md`, `AGENTS.md`, `DEVELOPMENT.md`, `ARCHITECTURE.md`; ADR.

## Arquivos previstos

`Reelix.sln`; `backend/Reelix.TestSupport/**`; `backend/Reelix.ArchitectureTests/**`; `backend/Reelix.E2EHost/**`; `backend/Reelix.UnitTests/**` (Support, Trait, workers, opções de URL); `backend/Reelix.Infrastructure/{Catalog,Notifications,Ratings}InfrastructureModule.cs` e as classes de opções; `coverage.runsettings`; `scripts/coverage-gate.py`; `.github/workflows/ci.yml`; `.docs/*`; `.adrs/0020-*`.

## Testes

Cada regra de arquitetura tem um teste positivo (assemblies reais) e um negativo (tipo-sonda no próprio projeto de teste que viola a regra). Workers: loop chama o caso de uso, cancelamento encerra, exceção num ciclo não derruba o host. URLs: default, custom em `Development`, custom em `Production` reprova. Host E2E: smoke em teste de integração (`/e2e/ready`, `/auth/me` 200/401, busca `e2e`).

## Riscos e rollback

Cecil lendo assemblies `net10.0` (provado por teste verde); piso oscilando entre máquinas (medir no CI, arredondar para baixo); host divergente do real (reusa `Program`). Rollback: reverter o commit; produção só muda na R12, com defaults iguais.

## Critério de pronto

`dotnet build` sem aviso novo; `dotnet test` verde inteiro, `--filter "Category!=Integration"` verde sem Docker, arquitetura verde com allowlist vazia; piso aplicado; host E2E respondendo; docs e ADR; commit e push.

## Perguntas abertas

As da spec §11, com as premissas acima.
