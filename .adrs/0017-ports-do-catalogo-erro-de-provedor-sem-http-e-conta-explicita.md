# 0017 — Ports do Catálogo para outros módulos, erro de provedor sem HTTP e conta explícita em Tracking e Lists

- **Status:** aceito
- **Data:** 2026-11-29

> Registrado pela spec `0015` (número definitivo atribuído pelo orquestrador na integração; era provisório `XXXX`). Aplica o ADR 0012 aos módulos Catalog, Tracking e Lists e fecha a dívida do `StatusCode` de `ExternalDependencyError` que ele deixou aberta.

## Contexto

`CatalogService`, `TrackingService` e `UserListsService` concentravam os 31 fluxos dos três módulos. `CatalogProviderException` carregava o status HTTP desde o adaptador até a Api; `TrackingCatalog` (Infrastructure) injetava o `CatalogService` concreto e fixava `"pt-BR"`; "o título existe no catálogo" tinha uma implementação em cada módulo, cada uma lendo `catalog_external_references`; os `GET` de Tracking e Lists criavam a conta. O contrato HTTP (rotas, status, JSON, `type`/`code`/`Retry-After`) não podia mudar.

## Decisão

1. **O Catalog expõe ports estreitos aos outros módulos**, implementados dentro dele: `ICatalogTitleExistence` (`ExistsAsync(id, tipo)`, `AllExistAsync(ids, tipo)`; `content_type` comparado em minúsculas) em `Persistence/Catalog/CatalogReferenceQueries`; `ICatalogReferenceReader` (provedor e id externo das referências, temporadas conhecidas); `ICatalogSeriesSeasons` (temporadas por id interno da série, implementado por um serviço do próprio Catalog) e `ICatalogGenres` (gêneros com cache, usado pelo Onboarding). Tracking e Lists só os injetam; Ratings e Users adotam `ICatalogTitleExistence` na spec `0016`. As páginas de Lists continuam com o `join` em `catalog_external_references` no adaptador (uma consulta por página).
2. **O erro de provedor não conhece HTTP.** `ExternalDependencyError` (e `CatalogProviderException`) carrega `Code`, `Kind` (`ExternalDependencyFailure`: requisição inválida, não encontrado, limite, indisponível, tempo esgotado, resposta inválida) e `RetryAfter`. Os adaptadores TMDB/OMDb escolhem o `Kind`; a Api traduz em **um** mapa (`Api/Errors/ExternalDependencyStatus`): cada código conhecido do catálogo tem seu status, e um código desconhecido cai no status do `Kind`.
3. **Conta explícita:** leituras (`GET` e `POST /title-status`) usam `FindAsync` e, sem conta, respondem como uma conta nova sem criar linha; escritas usam `EnsureAsync`. Antes de gravar um favorito, Lists garante a linha de `user_preferences` pelo port `IUserPreferencesProvisioner`, exposto pela Users, como passo explícito.
4. **Idioma e provedor padrão** em constante nomeada (`CatalogDefaults`: `pt-BR`, TMDB), reutilizada pelo Onboarding e pela spec `0016`.
5. **Regra de disponibilidade e progresso** em serviço puro (`EpisodeAvailability`) que recebe o instante.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Manter `StatusCode` inteiro no erro | Nenhuma mudança na Api | Application continua decidindo HTTP | Viola o ADR 0012 e o R6 da spec |
| Mapear só pelo `Kind` | Mapa menor | `configuration_error`/`not_configured` e `bad_response`/`invalid_response` têm o mesmo status, mas a spec pede o código como chave | O código é o contrato público (`code`/`type`); o `Kind` fica como reserva para códigos novos |
| Mover o `join` das listagens de Lists para o port de leitura | Lists sem nenhuma leitura da tabela do catálogo | Uma consulta extra por página e mudança de semântica de paginação | Custo sem ganho de contrato; registrado como premissa da spec |
| Port de existência por módulo consumidor | Nenhuma dependência entre módulos | Repetiria as quatro variantes | A spec exige um port do módulo dono |

## Consequências

- Positivas: a Application não referencia `System.Net`; o status de erro de provedor está num lugar só; os `GET` de Tracking e Lists não criam conta; cada fluxo é testável sozinho; a regra de disponibilidade roda com relógio fixo; os adaptadores TMDB/OMDb cabem em arquivos curtos (provedor, mapeamento, respostas).
- Negativas: mais tipos (31 casos de uso, 31 handlers, 12 ports novos); o progresso grava referências de catálogo ao ler temporadas (comportamento preservado); as listagens de Lists ainda leem a tabela do catálogo no adaptador.
- Impacto: sem migration e sem pacote novo; `CatalogService`, `CatalogGenreService`, `TrackingService`, `UserListsService`, `ITrackingRepository`, `ITrackingCatalog`, `TrackingCatalog` e `IUserListsRepository` deixam de existir; os testes que construíam `CatalogProviderException` com status passam a informar o `Kind`.
