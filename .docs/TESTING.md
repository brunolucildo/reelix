# TESTING.md — Como os testes funcionam e como a arquitetura é exercitada

> **Público:** quem avalia a estratégia de testes e quem vai escrever testes novos.
> **Verificado contra o código em:** 2026-11-29, spec `0021` (`backend/Reelix.UnitTests/`, `backend/Reelix.ArchitectureTests/`, `backend/Reelix.TestSupport/`, `backend/Reelix.E2EHost/`, `coverage.runsettings`, `scripts/coverage-gate.py`, `.github/workflows/ci.yml`, `mobile/package.json`).
> **Leitura relacionada:** `QA.md` (gates, baseline e registro de cada verificação), `ARCHITECTURE.md` §3.2 (stack-alvo de testes), `../.specs/0001-authentication.md` (variáveis e Supabase), `../.specs/0003-catalog.md` (provedores de catálogo).

`QA.md` diz **o que rodar** e **o que já foi verificado**. Este documento mostra **como** os testes funcionam: que peças da arquitetura cada camada usa de verdade e quais substitui, como o ambiente é montado, que convenções seguir e o que ainda não existe (mobile e o E2E em si), com a estratégia-alvo para cada lacuna.

**Em uma frase:** hoje o Reelix tem uma suíte backend sólida (xUnit, 873 testes em 2026-11-29: 26 de arquitetura, 678 de unidade que rodam sem Docker e 169 de integração com PostgreSQL; cobertura de linhas sem migrations de 97,24%, com piso de 97% no CI) e, no app mobile, Jest + React Native Testing Library (88 testes: `http-client`, primitivos, hooks e fluxos de entrada, tracking, listas e onboarding; piso de cobertura no CI, spec `0022`). O host de E2E (`Reelix.E2EHost`) existe; a suíte Playwright é da spec `0023`.

## 1. O princípio: quanto mais alto o teste, mais componentes reais

```mermaid
flowchart TB
  subgraph PG["HTTP + Postgres (Category=Integration, exige Docker)"]
    direction LR
    H2["Host real (Program)<br/>pipeline completo"] --> DB[("PostgreSQL 17 real<br/>Testcontainers + migrations")]
  end
  subgraph MEM["HTTP in-memory"]
    H1["Host real (Program)<br/>pipeline completo"] --> FK["Repositórios e provedores de catálogo falsos"]
  end
  subgraph SVC["Serviço de aplicação + modelo EF"]
    S["Serviços reais"] --> R["Repositórios escritos à mão<br/>ou DbContext sem conexão"]
  end
  subgraph DOM["Domínio"]
    D["Entidades e regras reais, sem dependências"]
  end
  JWT["JWT do TestJwt (RSA ou HS256)<br/>(PostConfigure de JwtBearerOptions)"] -.-> H1
  JWT -.-> H2
```

Os testes vivem em dois projetos xUnit, mais duas bibliotecas de apoio (spec `0021`):

| Projeto | O que é | Docker |
| --- | --- | --- |
| `backend/Reelix.UnitTests` | Domínio, casos de uso, adaptadores, modelo EF, HTTP in-memory e HTTP + Postgres. Os testes que sobem contêiner têm `[Trait("Category", "Integration")]` | Só os `Integration` |
| `backend/Reelix.ArchitectureTests` | Regras de camada e de forma sobre os 4 assemblies de produção (Mono.Cecil, ADR `0020`) | Não |
| `backend/Reelix.TestSupport` (biblioteca, sem xUnit) | `TestJwt`: tokens RSA ou HS256 e a configuração do `JwtBearerOptions` que confia só neles | — |
| `backend/Reelix.E2EHost` (executável) | A API real para o E2E da `0023`: banco em contêiner, JWT HS256, catálogo determinístico (§7.4) | Sim |

### 1.1 Quem é real e quem é substituído, por camada

| Componente | Domínio | Serviço de aplicação (fakes à mão) | Modelo / migration EF (sem conexão) | HTTP in-memory (fakes) | HTTP + Postgres (Testcontainers) | Produção |
| --- | --- | --- | --- | --- | --- | --- |
| Entidades e regras (`Reelix.Domain`) | **Reais** | Reais | Reais | Reais | Reais | Reais |
| Casos de uso (`Reelix.Application`) | — | **Reais** | — | Reais (os que a rota usa) | Reais | Reais |
| Repositórios / `ReelixDbContext` | — | Fake escrito à mão (`Stub*`, `Fake*`) | **Real**, mas sem abrir conexão (string `Host=localhost;...` nunca usada; comandos interceptados) | Fake só para conta, perfil e preferências; os demais ficam registrados como em produção e nenhum teste dessa classe os exercita (rotas só rejeitadas antes do handler ou atendidas pelos fakes) | **Real** (`DbContext` trocado para o contêiner) | Real |
| PostgreSQL | — | — | Não é consultado | Não é consultado | **Real**: `postgres:17-alpine`, `Database.MigrateAsync()` | Supabase (gerenciado) |
| Pipeline HTTP (roteamento, CORS, autenticação, autorização, rate limiter, Swagger) | — | — | — | **Real** (`Program` inteiro, ambiente `Development`) | **Real** | Real |
| Validação de JWT | — | — | — | **Real**, com a chave trocada pela do `TestJwt` (RSA) | **Real**, mesma troca | Chaves do Supabase (JWKS) ou segredo HS256 legado |
| Catálogo TMDB / OMDb | — | `ICatalogProvider` falso; adaptadores testados à parte com `HttpMessageHandler` falso | — | `ICatalogProvider` e `ICatalogGenreProvider` falsos | Registro de produção, sem credencial e **não exercitado** (a referência de catálogo é inserida direto no banco) | HTTP real (`api.themoviedb.org`, `www.omdbapi.com`) |
| Expo Push e OpenAI (moderação) | — | Só os adaptadores, com `HttpMessageHandler` falso (`ExpoPushClientTests`, `CommentModerationTests`) | — | Não exercitados | Não exercitados | HTTP real |
| Supabase Auth (emissão do token) | — | — | — | **Substituído**: o teste assina o próprio JWT | **Substituído** | Real |
| Workers (`CommentModerationWorker`, `SocialNotificationWorker`, `NotificationDeliveryWorker`) | — | Testados com relógio falso (`Workers/WorkerLoopTests`): ciclo, intervalo, falha e parada | — | Removidos do host (os testes chamam um ciclo por vez) | Idem | Reais |
| App mobile | — | — | — | — | — | Real |

A regra que a suíte segue: **código nosso roda de verdade**; só o que é de terceiros (Supabase Auth, TMDB, OMDb, Expo, OpenAI) é substituído, e o banco só é substituído onde o teste não precisa dele. A camada de cima (HTTP + Postgres) é a única que prova isolamento entre contas com SQL de verdade.

### 1.2 O que cada camada cobre hoje

| Camada | Onde está | Prova |
| --- | --- | --- |
| Domínio | `Domain/` (9 arquivos: conta, perfil, avaliação, comentário, listas, tracking, amizade, notificação, gamificação) | Invariantes e validações das entidades (`Create` rejeita nota fora de meia estrela, nome inválido, etc.) |
| Serviço de aplicação | `Catalog/CatalogServiceTests`, `Lists/UserListsServiceTests`, `Ratings/RatingsCommentsServiceTests`, `Social/SocialServiceTests`, `Tracking/TrackingServiceTests`, `Gamification/GamificationPersistenceTests` (parte de serviço) | Orquestração: identidade resolvida a partir do `sub`, idempotência, paginação, escopo por conta |
| Adaptador de provedor externo | `Catalog/CatalogProviderTests`, `Notifications/ExpoPushClientTests`, `Ratings/CommentModerationTests` | Mapeamento de resposta, autenticação do pedido, erro sanitizado, limite de taxa, sem expor corpo do provedor |
| Modelo / migration EF | `*PersistenceTests`, `*PersistenceModelTests`, `*MigrationTests`, `ListsPersistenceConfigurationTests` | Índices únicos, `CHECK`, comportamento de `DELETE`, RLS e `REVOKE` presentes na migration, SQL emitido (sem executar) |
| HTTP in-memory | `Api/AuthenticationEndpointTests` | 401 sem token (32 rotas em `[Theory]`), JWT inválido (emissor, audiência, assinatura, expirado), Swagger expõe as rotas, CORS de origem web configurada, `dev-auth.html` em Development, perfil/onboarding/catálogo com fakes |
| HTTP + Postgres | `Api/PostgresAuthorizationIntegrationTests`, `Characterization/*` | Isolamento entre contas em perfil, listas, avaliações, tracking, preferências e inbox de notificações, gamificação, pedido de amizade e feed social; escrita concorrente idempotente; respostas douradas das rotas |
| Workers | `Workers/WorkerLoopTests` | Ciclo na partida, repetição após o intervalo, falha de um ciclo logada sem derrubar o host, modo desligado, parada com o host |
| Configuração de provedores | `Infrastructure/ProviderBaseUrlTests` | Endereços de TMDB, OMDb, Expo e OpenAI: padrão igual ao real, local em `Development`/`Testing`, partida bloqueada em produção |
| Host de E2E | `E2EHost/E2EHostTests` (`Integration`) | `/e2e/ready`, JWT HS256 aceito e assinatura errada recusada, busca `e2e` com os ids fixos, temporada do stub |
| Arquitetura | `Reelix.ArchitectureTests` | 9 regras (§7.5), cada uma com uma sonda que a viola de propósito |

Contagem (2026-11-29, spec `0021`: 873 testes = 26 de arquitetura + 678 sem Docker + 169 de integração; antes da `0021`, 821 testes, 165 com Postgres, 656 sem Docker, após a spec `0016`; em 2026-11-24, após a `0014`, eram 607): em 2026-11-19 eram 202 testes (10 com Postgres); em 2026-11-23, após a spec `0013`, são 339 (13 com Postgres: `PostgresAuthorizationIntegrationTests` 10 e `UserAccountRepositoryPostgresTests` 3); os 47 casos de `AuthenticationEndpointTests` vêm da leitura do código (11 `[Fact]` + 32 rotas + 4 cenários de JWT inválido). Os 145 restantes (202 menos 57) são domínio, serviço, adaptador e modelo/migration EF; a divisão entre eles não é publicada porque `[Theory]` expande casos.

**Respostas douradas (spec `0015`, 2026-11-29: 744 testes):** as 31 rotas de Catalog, Tracking e Lists têm caracterização HTTP com status, `contentType`, `Retry-After`/`Location`, corpo JSON e, no Catalog, as chamadas feitas ao provedor, comparados com arquivos em `Characterization/Golden/0015/` (`GoldenResponse`). O Catalog roda in-memory com os adaptadores TMDB/OMDb reais sobre `FakeCatalogHttp`; Tracking e Lists rodam sobre PostgreSQL (`PostgresCharacterizationFixture`). Os arquivos foram gravados no código anterior ao refactor; para regravar de propósito, rode o teste com `REELIX_RECORD_GOLDEN=1` e revise o diff. Os testes dos casos de uso antigos usam composições de teste (`Common/UseCaseFlows.cs`) com a forma dos services removidos, sem mudar asserções.

**Respostas douradas (spec `0016`, 2026-11-29: 821 testes):** as 26 rotas de Ratings, Social e Users têm caracterização HTTP sobre PostgreSQL (`Characterization/*HttpCharacterizationTests.cs`, arquivos em `Golden/0016`), com ids gerados nomeados (`Spec0016CharacterizationBase.Name`) e o cursor decodificado no arquivo. Cobrem visibilidade e máscara de comentário por dono e por terceiro, entradas de enum em qualquer caixa e como número, as janelas de consentimento do feed, o desempate por id entre fontes (ordem de `uuid` do PostgreSQL), o pedido de amizade concorrente (1 relação, 1 evento, 409), os limites `reviews-write` (10), `social-search` (20) e `social-write` (8) por minuto e o worker de moderação (`CommentModerationCharacterizationTests`). Gravar de novo (`REELIX_RECORD_GOLDEN=1`) só sobre o código anterior a uma refatoração; empate de horário entre linhas torna a ordem dependente de GUID aleatório: avance o relógio falso entre as escritas. As regras de privacidade têm testes sem banco em `Domain/PrivacyPoliciesTests.cs`.

## 2. Como o ambiente de teste é montado

Não existe um interruptor global do tipo `NODE_ENV=test`. Cada classe de integração monta o seu host.

### 2.1 Fixtures

Ficam em `Reelix.UnitTests/Support/` (as de caracterização em `Characterization/`), cada uma em arquivo próprio:

| Fixture | Escopo | Faz o quê |
| --- | --- | --- |
| `AuthenticationApiFactory` (`WebApplicationFactory<Program>`) | Uma por classe (`IClassFixture`) | Ambiente `Development`; `TestHostSettings.Apply` passa `Supabase:Url`, `ConnectionStrings:Reelix` e a origem de CORS por `UseSetting` (nenhuma variável de ambiente do processo); troca conta, perfil, preferências e catálogo por fakes em memória; JWT do `TestJwt.Rsa()` |
| `PostgresAuthorizationFixture` (`IAsyncLifetime`) | Uma por classe | Sobe `postgres:17-alpine` (`Testcontainers.PostgreSql`), aplica as migrations com `Database.MigrateAsync()` e cria a `PostgresAuthorizationApiFactory`, que troca o `DbContext` para o contêiner |
| `PostgresCharacterizationFixture` (coleção) | Uma para todas as classes de caracterização | Um contêiner, dois hosts (push ligado e desligado), `FixedTimeProvider` compartilhado, catálogo e Expo falsos por `HttpMessageHandler`, log de comandos SQL |
| `FakeUserAccountRepository` | Por teste | O único fake de `IUserAccountRepository`: `EverySubjectHasAnAccount`, `Empty`, `SignedIn(conta)`, registro de chamadas e falha forçada |

Consequências práticas:

- **Docker só é necessário para os testes `Category=Integration` (169).** `dotnet test ... --filter "Category!=Integration"` roda os outros sem Docker.
- **Credenciais externas não são necessárias.** Nenhum teste usa User Secrets, projeto Supabase, TMDB, OMDb, Expo ou OpenAI.
- **O banco do Supabase nunca é tocado.** As fábricas passam a connection string por `UseSetting` e ainda substituem o `DbContext` pelo do contêiner. Se você criar uma fixture nova, repita esse cuidado: **nunca** deixe um teste herdar a connection string dos User Secrets.

### 2.2 Autenticação simulada (`TestJwt`)

O teste não fala com o Supabase. `Reelix.TestSupport/TestJwt.cs` é a única fábrica de tokens (e o único lugar que gera chave RSA de teste):

1. `TestJwt.Rsa()` cria um par RSA de 2048 bits (e um segundo, "estrangeiro"); `TestJwt.Hs256(segredo, emissor)` usa o segredo HS256, como o host de E2E.
2. `services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, jwt.ApplyTo)` zera `Authority` e `ConfigurationManager` (o handler **não** baixa metadados OIDC) e confia só nessa chave e nesse emissor.
3. `jwt.Create(subject)` assina um token válido (`aud = authenticated`, `sub` = o GUID do teste, 5 minutos); `jwt.Create(cenário, subject)` cobre `wrong-issuer`, `wrong-audience`, `expired` e `invalid-signature`.
4. O restante da validação é o de produção. A validade usa o relógio do sistema de propósito: o handler JwtBearer valida contra ele, não contra o `TimeProvider` do app.

Isso testa o **nosso** pipeline de autorização (identidade vem de `sub`, nunca do cliente), mas **não** prova que o Supabase real emite tokens que a API aceita; esse elo é verificado à mão (`QA.md` §1 e §5).

### 2.3 Dados de teste: criar, isolar e limpar

| Preocupação | Como é resolvida hoje |
| --- | --- |
| Usuários | Cada teste cria sujeitos com `Guid.NewGuid()` (dono e "outro"); a conta interna nasce na primeira chamada autenticada |
| Isolamento entre testes | Por identidade nova, não por limpeza: os testes de um mesmo contêiner não apagam dados uns dos outros |
| Limpeza | O contêiner é descartado no fim da classe; nada sobra |
| Dados de catálogo | A referência de título é inserida direto no `DbContext` (`CreateMovieReferenceAsync`), sem chamar TMDB |
| Notificações | Inseridas direto no banco (`CreateNotificationAsync`), sem passar pelo worker ou pelo Expo |
| Paralelismo | O xUnit roda classes em paralelo; as classes de caracterização compartilham uma coleção (um contêiner). Nenhuma fábrica mexe em variável de ambiente do processo (spec `0021`): **qualquer fábrica nova deve passar a configuração por `UseSetting`** |

## 3. O mesmo requisito, nas camadas

Uma boa estratégia **não repete** o mesmo teste em toda camada: cada uma prova o que só ela pode provar. Exemplo real: "uma lista privada só pode ser lida, alterada ou apagada pelo dono".

| Camada | O que prova | Arquivo |
| --- | --- | --- |
| Domínio | A regra dos campos: nome e descrição normalizados, nome inválido e descrição acima do limite rejeitados | `Domain/UserListsDomainTests.cs` |
| Serviço de aplicação | A orquestração: a conta vem do `sub` autenticado e outra conta não recebe a lista privada (`GetCustomList_DoesNotReturnAnotherAccountsPrivateList`) | `Lists/UserListsServiceTests.cs` |
| Modelo EF | A estrutura que sustenta a regra: unicidade dos títulos, itens da lista em cascata sem apagar a referência de catálogo | `Lists/ListsPersistenceConfigurationTests.cs` |
| HTTP in-memory | O contrato de borda: `/api/v1/lists` responde 401 sem token | `Api/AuthenticationEndpointTests.cs` (`UserEndpoints_RejectAnonymousRequests`) |
| HTTP + Postgres | O comportamento ponta a ponta: o dono cria (201); outra conta recebe 404 ao ler, atualizar e apagar | `Api/PostgresAuthorizationIntegrationTests.cs` (`CustomLists_CannotBeReadUpdatedOrDeletedByAnotherAccount`) |

## 4. Anatomia de um teste HTTP + Postgres (passo a passo)

1. **A fixture sobe o ambiente uma vez por classe:** contêiner `postgres:17-alpine`, migrations aplicadas, `PostgresAuthorizationApiFactory` criada. O construtor da classe de teste pega um `HttpClient` da fábrica.
2. **O teste cria identidades:** `ownerSubject = Guid.NewGuid()` e `otherSubject = Guid.NewGuid()`.
3. **Monta a requisição autenticada:** `CreateAuthorizedRequest(método, rota, subject)` coloca `Authorization: Bearer <JWT RSA>` com `sub` igual ao sujeito.
4. **Executa como o dono** (`POST /api/v1/lists` → 201) e guarda o id devolvido.
5. **Executa como o outro** (`GET`, `PUT`, `DELETE` na mesma lista) e afirma o resultado negativo (404, não 403: o recurso de outra conta não é revelado).
6. **Afirma o que importa no contrato** (status e campos do JSON) e, quando útil, lê de volta pela própria API como o dono (o `DbContext` da fixture é usado só para semear, como em `CreateMovieReferenceAsync`).

Para concorrência, `ConcurrentMovieTrackingMarks_KeepOneRecordPerAccountAndTitle` dispara 8 `PUT` simultâneos para o mesmo filme e a mesma conta, exige 200 em todos e confere pelo histórico que existe um único registro.

## 5. Convenções de nomes e estrutura

| Item | Convenção (observada em todos os arquivos) |
| --- | --- |
| Pasta | Uma por módulo: `Api`, `Catalog`, `Domain`, `Gamification`, `Lists`, `Notifications`, `Ratings`, `Social`, `Tracking`; mais `Characterization/` (respostas douradas), `Workers/`, `Infrastructure/`, `E2EHost/`, `Common/` e `Support/` (fábricas, fixtures e fakes compartilhados, com `using` global); `Domain/` guarda só testes de entidade |
| Classe | `public sealed class <Feature><Aspecto>Tests` (`TrackingServiceTests`, `SocialPersistenceModelTests`, `CatalogMigrationTests`); o sufixo diz a camada: `*DomainTests`/entidade, `*ServiceTests`, `*PersistenceTests`/`*ModelTests`/`*MigrationTests`, `*EndpointTests`, `*IntegrationTests` |
| Método | `Sujeito_Comportamento` (`MarkMovie_IsIdempotentAndAllowsDateCorrection`, `AccountEndpoint_RejectsInvalidJwt`) |
| Atributos | `[Fact]`, `[Theory]` + `[InlineData]`; `using Xunit` é global (via `.csproj`); **todo teste que sobe contêiner leva `[Trait("Category", "Integration")]`** na classe |
| Asserções | `Assert` do xUnit. **Sem Moq, NSubstitute ou FluentAssertions** (não estão referenciados) |
| Fakes | Classes `private sealed` aninhadas no arquivo do teste, escritas à mão, ou o `StubRepository<T>` (`DispatchProxy`) para ports largos. A conta autenticada usa sempre o `FakeUserAccountRepository` de `Support/` (nunca uma cópia local). Relógio: `FixedTimeProvider` (instante fixo) ou `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`, quando há timers) |
| Dados | Sempre `Guid.NewGuid()` para identidades; nada de dado fixo compartilhado entre testes |
| Nulabilidade | `Nullable` e `ImplicitUsings` habilitados no projeto |

## 6. Como escrever um teste novo (backend)

1. **Escolha a camada pelo que quer provar:** regra de uma entidade → domínio; orquestração, escopo por conta, idempotência → serviço com fakes; índice, `CHECK`, cascade, RLS na migration → modelo/migration EF; contrato HTTP e autenticação → HTTP in-memory; isolamento entre contas e comportamento com SQL real → HTTP + Postgres.
2. **Não chame provedor real.** TMDB, OMDb, Expo e OpenAI entram por `HttpMessageHandler` falso (adaptador) ou por fake da porta (`ICatalogProvider`, etc.). Em `Development`/`Testing` os endereços também podem apontar para um servidor local (`Catalog:Tmdb:BaseUrl`, `Catalog:Omdb:BaseUrl`, `ExpoPush:BaseUrl`, `OpenAI:SpoilerAnalysis:BaseUrl`); em produção a API não sobe com endereço diferente do real.
3. **Nunca use a connection string dos User Secrets.** Em teste de integração, use o contêiner da fixture (ou uma fábrica que sobrescreve `ConnectionStrings:Reelix`).
4. **Se for HTTP, autentique com o JWT da fábrica** (`CreateToken(...)`, que delega ao `TestJwt`), nunca com token real do Supabase.
5. **Se o teste sobe contêiner, marque a classe com `[Trait("Category", "Integration")]`**; o filtro sem Docker depende disso.
6. **Crie a identidade no teste** (`Guid.NewGuid()`); não dependa de dado deixado por outro teste.
7. **Para autorização, afirme o caso negativo:** outra conta recebe 404/403/401 e o dado do dono não muda.
8. **Se criar um fake de repositório, rode o mesmo cenário ao menos uma vez na camada HTTP + Postgres:** o fake pode mentir; o banco real não.
9. **Rode `dotnet test Reelix.sln --configuration Release --no-restore`** (`QA.md` §3) antes de declarar pronto. Para iterar: `--filter "FullyQualifiedName~<Classe>"`; sem Docker: `--filter "Category!=Integration"`; só integração: `--filter "Category=Integration"`; só arquitetura: `dotnet test backend/Reelix.ArchitectureTests --configuration Release`.
10. **Mudou camada, módulo ou handler?** As regras de `Reelix.ArchitectureTests` (§7.5) dizem se a mudança respeita o `ARCHITECTURE.md` §4.2. Não relaxe uma regra para passar: uma exceção temporária vai na allowlist com motivo e spec que a remove.

## 7. O que falta e a estratégia-alvo

### 7.1 Lacunas (verificadas em 2026-11-19; atualizadas pela spec `0021` em 2026-11-29)

| Lacuna | Evidência | Impacto |
| --- | --- | --- |
| ~~Sem testes mobile~~ | **Resolvido (`0022`):** Jest + jest-expo + RNTL, 88 testes, piso de cobertura no CI (§7.3) | — |
| **Sem E2E** | Nenhum Playwright/Detox/Maestro no repositório. O backend para ele existe desde a `0021` (`Reelix.E2EHost`, §7.4); a suíte é da `0023` | A jornada completa (app + API + banco) só é exercitada à mão |
| ~~Sem testes de arquitetura~~ | **Resolvido (`0021`):** `Reelix.ArchitectureTests`, 9 regras, allowlist vazia (§7.5) | — |
| ~~Cobertura não medida~~ | **Resolvido (`0021`):** 97,24% de linhas sem migrations, piso de 97% no CI (§7.6) | — |
| ~~Workers sem teste~~ | **Resolvido (`0021`):** `Workers/WorkerLoopTests` com relógio falso | — |
| **Sem teste de contrato OpenAPI** | Só se verifica que o Swagger lista rotas | Mudança de contrato não quebra nada automaticamente; o mobile valida payloads com Zod apenas em runtime |
| **CI não falha por vulnerabilidade NuGet** | `dotnet package list --vulnerable` não falha o job; só NU1903/NU1904 no restore | Ver `QA.md` §6 |
| **Integração Postgres depende de Docker no runner** | O job `backend` roda `ubuntu-latest` (com Docker); localmente depende do daemon | Sem Docker, rode `--filter "Category!=Integration"`; os 169 de integração ficam para o CI |

### 7.2 Pirâmide-alvo

```mermaid
flowchart TB
  E2E["E2E: Playwright sobre o Expo web<br/>poucos, jornadas críticas"] --- INT
  INT["Integração backend (existe): xUnit + WebApplicationFactory + Testcontainers"] --- COMP
  COMP["Unidade e componente mobile (existe): Jest + jest-expo + React Native Testing Library"] --- UNIT
  UNIT["Unidade backend (existe): domínio, casos de uso com fakes, modelo EF<br/>+ testes de arquitetura (existe)"]
```

**Estado-alvo por camada** (linhas marcadas **Existe** são fato; as demais, proposta):

| Camada | Ferramenta | Situação | O que cobrir primeiro |
| --- | --- | --- | --- |
| Domínio e caso de uso (backend) | xUnit | **Existe** | Manter |
| HTTP + Postgres (backend) | xUnit + Testcontainers | **Existe** | Ampliar rotas e cenários concorrentes |
| Arquitetura (backend) | xUnit + Mono.Cecil, `Reelix.ArchitectureTests` (ADR `0020`) | **Existe** | §7.5 |
| Unidade e componente (mobile) | Jest com `jest-expo` + React Native Testing Library; `npm test` | **Existe** (§7.3) | Ampliar: telas de busca, título, Amigos, notificações e perfil |
| E2E | Playwright sobre o Expo web (script `npm run test:e2e`) | Proposta | Login, onboarding, busca, marcar como assistido, lista, logout |
| Cobertura | `coverlet.collector` + `scripts/coverage-gate.py` (backend); `coverageThreshold` do Jest (mobile) | **Existe** (backend 97%; mobile 27/27/21/20, §7.3) | Subir os pisos com a medição |

### 7.3 Mobile: Jest + jest-expo + React Native Testing Library (spec `0022`)

**Comandos** (em `mobile/`): `npm test` (roda tudo, sem rede, sem `.env` e sem credencial), `npm run test:watch`, `npm run test:coverage` (gera `coverage/` e aplica o piso). No CI, o job `mobile` roda `npm run test:coverage -- --ci` depois do `tsc` e antes do `npm audit`, e publica `coverage/` como artefato.

**Pilha:** `jest-expo` ~58.0.14 (preset do SDK 58, que já traz o `transformIgnorePatterns` da documentação do Expo e mapeia os `paths` do `tsconfig`), Jest 30, `@testing-library/react-native` 14 (render e `renderHook` **assíncronos**, matchers como `toBeOnTheScreen` já inclusos), `@react-native/jest-preset` (peer do `jest-expo`) e `@types/jest` (declarado em `tsconfig.json` → `types`, porque o TypeScript 6 não inclui `@types` sozinho). ADR `0021`.

**Configuração** (`mobile/jest.config.js` e `mobile/jest/setup.ts`):

- O ambiente é fixado antes de qualquer import: `EXPO_NO_DOTENV=1`, `EXPO_PUBLIC_SUPABASE_URL=https://test.invalid`, chave publicável fictícia, `EXPO_PUBLIC_API_URL=http://localhost:5035` e `TZ=America/Sao_Paulo`. Um `mobile/.env` local não influencia os testes (verificado com valores sentinela).
- `resolver: 'react-native-reanimated/jest/resolver'`: o resolver oficial do Reanimated 4/Worklets carrega as implementações JS em vez das nativas.
- `moduleNameMapper`: `@/assets/*` antes de `@/*`; `.svg` vira um componente vazio (`jest/svg-mock.tsx`).
- Mocks globais: `@/services/supabase` (sessão controlável), `expo-router` (router espião), `expo-linking.createURL` (deep link com o esquema `reelix`), `expo-secure-store` (memória), `expo-notifications` e `react-native-safe-area-context` (mock oficial). A RNTL espera até 3 s em `findBy`/`waitFor` (a instrumentação de cobertura deixa o render mais lento).

**Utilitários** (`mobile/src/test-utils/`, fora da cobertura):

| Utilitário | Para quê |
| --- | --- |
| `fake-fetch.ts` | `onRequest(método, caminho, resposta)` registra a resposta de uma rota (caminho com query string; várias respostas são usadas em ordem); `sentRequests()` mostra o que o app enviou (método, URL, cabeçalhos, corpo); `failNetwork()` simula falta de rede. **Rota não registrada reprova o teste** no `afterEach`, então nenhuma chamada passa despercebida nem sai da máquina. Sem MSW (premissa da spec): o app usa o `fetch` global |
| `supabase-mock.ts` | `signInTestUser()`, `clearTestSession()` e os métodos de `supabase.auth` como `jest.fn` (ex.: `supabase.auth.signUp.mockResolvedValueOnce(...)`) |
| `render.tsx` | `renderWithProviders` e `renderHookWithProviders`: `QueryClient` novo por teste (sem retry, sem timers de GC), `ToastProvider` e `AuthProvider` reais; começa com sessão (`signedIn: false` para telas de entrada) |
| `router-mock.tsx` | `mockRouter` (spy de `push`/`replace`/`back`), `setSearchParams` para parâmetros de rota; `Link` vira um link pressionável e `Redirect` registra `replace`. Navegação real fica para o E2E (`0023`) |
| `toast.ts` | `errorToastText()`/`queryErrorToast()`: o toast de erro é uma `View` com papel `alert` (não "acessível" para não engolir o botão "Fechar aviso"), então o teste sobe do título até o contêiner com esse papel |

**Convenções:**

- Testes `*.test.ts(x)` ao lado do código em `src/`; **nunca em `src/app`** (todo arquivo ali vira rota). Testes de tela ficam em `src/__tests__/screens/` e importam a tela de `@/app/...`.
- Um comportamento por teste, pelo seam público (função, hook, componente, tela). Nada de snapshot, estilo privado ou contagem de renders.
- Consultas por `getByRole`, `getByLabelText` e `getByText`, com estados (`busy: false`, `disabled: false`) quando a ação depende deles. **`testID` só onde não houver nome acessível natural**, no padrão `<feature>-<elemento>`; hoje nenhum teste precisou de um.
- Hooks do React Query: o React Query só re-renderiza quando muda um campo **lido durante o render** (tracked queries). No `renderHook`, leia no callback os campos que o teste afirma (ex.: `const { data, isError } = useTrackingHistory(); return { data, isError };`), como uma tela faria.
- Erro de API se afirma no **toast** (`errorToastText`), validação de campo **inline** (`findByText`).

**O que existe** (2026-11-29: 88 testes em 18 arquivos, ~6 s): `http-client` e `ApiError`, `createQueryClient` (401 global), fábricas de query key, `lib/format`, `auth-errors`, `api-url` (regras de HTTPS), `auth-redirect`, schemas de autenticação; primitivos `Button`, `Input`, `EmptyState` e `ConfirmDialog`; `ToastProvider` (papel, 5 s com relógio falso, "Fechar aviso"); hooks de tracking e de listas; telas: entrada e cadastro (validação inline × falha em toast), 401 global (sessão encerrada uma vez, toast "Sua sessão expirou"), marcar/desmarcar filme, onboarding retomável e listas (criar, editar, excluir com cancelar e confirmar).

**Cobertura:** linhas 27,73%, statements 27,05%, funções 21,26%, ramos 20,19% (2026-11-29). O piso do `coverageThreshold` é a medição arredondada para baixo (27/27/21/20) e reprova o `npm run test:coverage`; suba-o quando a cobertura subir. Meta (não piso) de 80% de linhas em `src/services`, `src/lib`, hooks e `components/ui`: `lib` está em 88,8%; os outros grupos ainda estão abaixo.

### 7.4 E2E: Playwright sobre o Expo web (host pronto na `0021`; suíte na `0023`)

**Host de E2E (spec `0021`, existe):** `dotnet run --project backend/Reelix.E2EHost --urls http://127.0.0.1:5135` (Docker ativo) sobe um PostgreSQL 17 novo em contêiner, aplica as migrations e serve o `Program` real em `Development` até Ctrl+C/SIGTERM, quando remove o contêiner. Ele:

- aceita JWT HS256 assinado com `Supabase__JwtSecret` (emissor `{Supabase__Url}/auth/v1`; ambos por variável de ambiente, com padrões locais `http://127.0.0.1:54321` e um segredo só de teste) sem baixar metadados do Supabase;
- troca o catálogo por um stub determinístico (`StubCatalog`): busca com `e2e` devolve os filmes `900001` ("Farol de Areia") e `900002` ("Órbita Lenta") e a série `900101` ("Cidade Submersa", temporada 1 com os episódios `9001011` e `9001012`), todos do provedor `tmdb`, sem pôster; gêneros, detalhe, temporada e descoberta (popular e próximas devolvem os títulos do tipo) também vêm do stub;
- mantém push e OpenAI desligados (nenhuma requisição sai da máquina), libera CORS para `http://localhost:8081` (`E2E__AllowedOrigin` muda) e responde `GET /e2e/ready` com 200 quando está pronto;
- recusa servir se a API não estiver usando o banco do contêiner.

Isso resolve os riscos 1, 2, 3 e 6 da tabela abaixo; os demais continuam para a `0023`.

**Por que web:** `react-native-web ~0.21.4` e o script `npm run web` existem, `accessibilityLabel`/`accessibilityRole` viram `aria-label`/`role` e permitem seletores semânticos do Playwright. Limite: **não prova nada do nativo** (deep link, SecureStore, push, TalkBack), que continuam no checklist manual (`QA.md` §5).

**Estratégia de autenticação sugerida (hipótese, ainda não montada nem testada):**

```mermaid
flowchart LR
  PW["Playwright"] -->|"localStorage['reelix-auth-session'] = sessão com JWT HS256"| WEB["Expo web (porta 8081 ou 8087)"]
  WEB -->|"Authorization: Bearer"| API["Reelix.Api real<br/>(Development, porta 5035)"]
  API --> PGC[("PostgreSQL 17<br/>Testcontainers / Docker")]
  API -. "catálogo" .-> STUB["stub (a definir)"]
```

1. **Banco:** contêiner `postgres:17-alpine` descartável, criado no `globalSetup` do Playwright (Testcontainers para Node ou `docker run`). Como `Program.cs` **não executa migration**, o `globalSetup` precisa aplicar o schema: `dotnet tool run dotnet-ef database update` com `ConnectionStrings__Reelix` apontando para o contêiner, ou o script idempotente (`dotnet-ef migrations script --idempotent`, o mesmo gerado pela CI) via `psql`.
2. **API:** `dotnet run --project backend/Reelix.Api/Reelix.Api.csproj --launch-profile http` (Development) com variáveis `ConnectionStrings__Reelix` (contêiner), `Supabase__Url`, `Supabase__JwtSecret` (segredo aleatório de teste, gerado a cada execução, **nunca** o segredo real) e `Cors__AllowedOrigins__0` com a origem do Expo web (o `appsettings.Development.json` já libera `localhost`/`127.0.0.1` nas portas 8081 e 8087).
3. **Token:** o teste assina um JWT HS256 com o mesmo `Supabase__JwtSecret` (`iss = {Supabase__Url}/auth/v1`, `aud = authenticated`, `sub` = GUID de teste).
4. **Sessão no app:** antes de abrir a página, `page.addInitScript` grava no `localStorage` a chave `reelix-auth-session` (valor de `storageKey` em `src/services/supabase.ts`; no web o armazenamento é `localStorage`) com o objeto de sessão do supabase-js (`access_token`, `refresh_token`, `expires_at`, `token_type`, `user`). O fluxo de login pela tela fica num teste separado, contra um Supabase de desenvolvimento.
5. **Catálogo:** determinismo exige um stub de TMDB/OMDb (ver riscos).

**Riscos e pontos a validar antes de adotar** (descobertos na leitura do código, não testados):

| # | Ponto | Por quê |
| --- | --- | --- |
| 1 | **Resolvido pelo `Reelix.E2EHost` (`0021`).** **`Authority` é sempre definida** (`Program.cs`, `options.Authority = issuer`) | Mesmo com `Supabase__JwtSecret`, o handler tenta baixar metadados OIDC de `{Supabase__Url}/auth/v1/.well-known/openid-configuration`. Os testes xUnit evitam isso zerando `Authority`/`ConfigurationManager` via `PostConfigure`. No E2E é preciso ou um `Supabase__Url` alcançável (projeto de desenvolvimento) ou um servidor local mínimo que responda o documento de metadados (em Development, `Supabase__Url` pode ser `http://` e `RequireHttpsMetadata` é falso) |
| 2 | **Resolvido pelo `Reelix.E2EHost` (`0021`).** **Endereços de TMDB/OMDb são fixos em código** (`DependencyInjection.cs`) | Não dá para apontar o catálogo para um stub só com variável de ambiente. Alternativas: (a) expor a base URL por configuração (mudança de código); (b) um host de teste dedicado em .NET que reutilize os fakes do xUnit e `PostConfigure<JwtBearerOptions>` (resolve também o risco 1); (c) usar TMDB real com token de desenvolvimento (não determinístico, depende de rede e cota) |
| 3 | **Resolvido pelo `Reelix.E2EHost` (`0021`).** **User Secrets do desenvolvedor vazam para a API de E2E** | Em Development a API lê os User Secrets (inclui credenciais TMDB/OMDb e a connection string do Supabase). Variáveis de ambiente prevalecem, mas o E2E deve **sempre** definir `ConnectionStrings__Reelix` e conferir que o host não é o do Supabase antes de rodar (a semeadura será por SQL) |
| 4 | **`app.json` tem `web.output: "server"`** | Confirmar se `expo start --web` em dev e o modo escolhido para o CI (`expo export -p web` + servidor estático/`expo serve`) funcionam com renderização no servidor e `localStorage` ausente nela |
| 5 | **Sessão injetada vs. refresh** | `supabase-js` tem `autoRefreshToken: true`; se `expires_at` estiver vencido ou o formato divergir, tentará falar com `EXPO_PUBLIC_SUPABASE_URL`. O `signOut({ scope: 'local' })` também pode chamar o servidor. Validar com `EXPO_PUBLIC_SUPABASE_URL` apontando para o mesmo servidor de metadados/stub |
| 6 | **Resolvido pelo `Reelix.E2EHost` (`0021`).** **Workers rodam junto com a API** | `CommentModerationWorker`, `SocialNotificationWorker` e `NotificationDeliveryWorker` sobem no `Program`; push e OpenAI estão desativados por padrão, mas o E2E não deve habilitá-los |
| 7 | **Resolvido (`0020`).** `Alert.alert` no web | O app não usa mais `Alert.alert`: toda confirmação é `ConfirmDialog`, que funciona no web |
| 8 | **Portas e CORS** | O `webServer` do Playwright deve usar 8081 ou 8087 (ou definir `Cors__AllowedOrigins__N`); a 5035 já é a da API local do desenvolvedor, então o E2E deve usar porta própria (`--urls`) e `EXPO_PUBLIC_API_URL` correspondente |

**Isolamento sugerido:** o E2E sobe API e banco **novos** a cada execução (nunca reutilizar a API de desenvolvimento), limpa tudo derrubando o contêiner e semeia por SQL o mínimo (conta, referência de catálogo). Nada de rodar contra o Supabase compartilhado.

### 7.5 Testes de arquitetura (spec `0021`)

`backend/Reelix.ArchitectureTests` referencia só os quatro assemblies de produção (sem `Reelix.UnitTests`, sem Docker) e lê o IL compilado com Mono.Cecil (ADR `0020`). A camada de um tipo vem do namespace, o que permite as sondas em `Probes/ArchitectureProbes.cs`: cada regra tem um tipo que a viola de propósito e um teste que exige a violação reportada, para uma regra não passar "por não enxergar nada".

| Regra | O que verifica |
| --- | --- |
| `domain-isolated` | `Reelix.Domain` não depende de Application, Infrastructure, Api, EF Core nem ASP.NET Core |
| `application-without-infrastructure` | Application não usa EF Core, Infrastructure, Api, `System.Net.Http` nem `HttpStatusCode` |
| `infrastructure-without-api` | Infrastructure não depende de Api |
| `api-contracts-without-domain` | `Contracts/`, `Handlers/` e `*Endpoints` da Api não usam tipos de Domain |
| `handler-has-one-use-case` | Cada `*Handler` em `Handlers/` recebe exatamente um caso de uso |
| `no-system-clock` | Domain e Application não chamam `DateTime(Offset).Now/UtcNow/Today` (varredura de IL) |
| `services-are-small` | Nenhum `*Service` de Application com mais de 5 métodos públicos |
| `module-reads-only-its-tables` | Um módulo só lê os `DbSet` que possui (mapa do `ARCHITECTURE.md` §4.2 em `Boundaries.cs`, por propriedade do `ReelixDbContext` ou `Set<T>()`); E1 (Notifications lê o outbox `social_events`, ADR 0007) é exceção permanente; E2 (`user_favorite_titles`) tem dois donos |
| `module-uses-only-ports` | Um módulo não usa repositório nem adaptador de Infrastructure de outro módulo, só os ports (o `IUserAccountRepository` é exposto pelo Authentication) |

Tipos do dono que passam pelo port do dono (por exemplo, `UserAccount` devolvido pelo `IUserAccountRepository`) e chaves estrangeiras nas configurações EF não são violação: a fronteira do §4.2 é não ler a tabela nem usar o adaptador de outro módulo. A **allowlist temporária** (`Allowlist.cs`) está vazia; uma entrada nova precisa de motivo e da spec que a remove, e uma entrada que deixou de ser violada reprova o teste. Uma tabela nova sem dono em `Boundaries.cs` também reprova.

### 7.6 Cobertura (spec `0021`)

`coverage.runsettings` (raiz) mede linhas dos quatro assemblies de produção, sem `Migrations` e sem código gerado do OpenAPI; `scripts/coverage-gate.py` soma os relatórios Cobertura da unidade e da integração (uma linha conta como coberta se qualquer execução a atingiu), imprime a tabela por assembly e reprova abaixo do piso.

```bash
dotnet test backend/Reelix.UnitTests --configuration Release --settings coverage.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults/all
python3 scripts/coverage-gate.py --min 97 $(find TestResults -name coverage.cobertura.xml)
```

Medição de 2026-11-29: **97,24%** (Api 96,5%, Application 99,4%, Domain 95,3%, Infrastructure 96,6%); piso no CI **97%** (medição arredondada para baixo). Não baixe o piso para aprovar um PR; suba-o quando a medição subir de forma estável. No mobile, a cobertura nasce junto com o runner (§7.3).

## 8. Gates e CI

| Onde roda | O que roda |
| --- | --- |
| Local (antes de integrar) | `dotnet restore`, `dotnet build`, `dotnet test` (backend; sem Docker: `--filter "Category!=Integration"`) e `npm run lint`, `npx tsc --noEmit`, `npm audit --audit-level=high` (mobile); a ordem e os critérios estão em `QA.md` §3 |
| **CI no GitHub** (`.github/workflows/ci.yml`; `pull_request`, `push`, `workflow_dispatch`) — job `backend` | Gitleaks (histórico completo); `dotnet restore` com NU1903/NU1904 como erro; `dotnet build`; **testes de arquitetura primeiro** (falha rápida); testes de unidade (`Category!=Integration`) e de integração (`Category=Integration`, Testcontainers), ambos com cobertura; **piso de cobertura** (`scripts/coverage-gate.py --min 97`, resumo no job); TRX, Cobertura e resumo como artefato de 7 dias; script idempotente de migrations (artefato de 14 dias); `dotnet package list --vulnerable` (informativo) |
| CI — job `mobile` (Node 22) | `npm ci`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage -- --ci` (com piso; `coverage/` como artefato de 7 dias), `npm audit --audit-level=high` |
| Proteção de `main` | PR obrigatório e checks `backend` e `mobile` verdes, com branch atualizada (registro da fotografia de 2026-11-04, atualizada até 2026-11-05; ver `QA.md` §1.2) |
| **Ainda inexistente** | E2E (`0023`), teste de contrato OpenAPI |

O runner `ubuntu-latest` tem Docker, então os testes de integração rodam no job `backend`. O aviso `NU1900` visto localmente vem de um feed privado na configuração NuGet da máquina e não afeta o CI, que restaura só de `nuget.org`.
