# 0018 — Políticas de privacidade no Domain e fronteiras entre módulos por port do dono

- **Status:** aceito
- **Data:** 2026-11-29

> Registrado pela spec `0016` (`.specs/0016-backend-ratings-social-users-auth-casos-de-uso.md`). Aplica o ADR `0012` a Ratings, Social, Users e Authentication e fecha o épico de backend; complementa os ADRs `0007` (outbox), `0014` e `0017` (ports estreitos).

## Contexto

Antes da spec `0016`, os repositórios de Ratings e Social decidiam quem vê o quê: visibilidade e máscara de comentário, nome de exibição ("Usuário Reelix" em 6 cópias), descobribilidade de perfil, janelas de consentimento do feed e o evento social de uma amizade. Havia 19 pares "módulo lê tabela de outro módulo" (Social lendo `tracking_records`, `user_ratings` e `user_favorite_titles`; Gamification lendo amizades, perfis, contas e o catálogo; Lists e Users lendo o catálogo). Essas regras só eram testáveis com banco, e uma mudança de esquema de um módulo quebrava outros sem aviso. O contrato HTTP não podia mudar.

## Decisão

As regras de privacidade e consentimento são políticas puras do Domain (`DisplayNamePolicy`, `ProfileDiscovery`, `SharingWindow`, `CommentVisibility`), aplicadas como expressão pela consulta quando a paginação exige; e cada leitura cruzada é um port exposto pelo módulo dono e implementado na pasta dele (`Persistence/<Dono>/`), com uma única exceção documentada (E1, o outbox `social_events`).

Detalhes que fazem parte da decisão:

- O caso de uso decide o evento social (`friend.requested`, `friend.accepted`); o repositório o recebe pronto e grava na mesma transação da relação.
- O feed pede a Tracking e a Ratings a atividade de cada amigo a partir da janela dele (`unnest` de contas e inícios em SQL, para a página ser cortada depois do filtro) e mescla por `(data desc, id desc)`, com o id na ordem do `uuid` do PostgreSQL (comparação ordinal do texto do GUID).
- Leituras que precisam de snapshot (`RepeatableRead`: estatísticas e ranking de Gamification) compõem os ports dentro da transação do mesmo `DbContext` do escopo.
- Os 409 de Social mantêm o título por rota com `ApplicationProblemOptions.ConflictTitle`.
- O classificador de spoilers traduz HTTP, JSON e timeout em `CommentClassificationFailedException` (um `ExternalDependencyError`), e o worker só conhece esse erro.
- As configurações do EF Core são `IEntityTypeConfiguration<T>` na pasta do módulo dono, carregadas por `ApplyConfigurationsFromAssembly`.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Manter os joins entre tabelas de módulos nos repositórios | Uma consulta por tela; menos código | Regra de privacidade presa ao SQL e sem teste unitário; acoplamento de esquema entre módulos | É exatamente a dívida §6.1 itens 1 e 8 |
| Views ou funções SQL por módulo | Fronteira no banco; uma consulta | Exige migration (proibida pela spec) e move regra para o banco | Fora do escopo e pior para testar |
| Mesclar o feed em memória sem janela no SQL (filtrar depois) | Consulta mais simples | Uma página cortada antes do filtro perde itens | Muda o conteúdo das páginas |
| Lista de amizades e perfis por evento/projeção local | Leituras locais rápidas | Consistência eventual e mais infraestrutura | Desproporcional ao volume atual |

## Consequências

- Positivas: privacidade e consentimento testados sem banco (`Domain/PrivacyPoliciesTests.cs`); `dbsets-by-module.mjs --strict` impede regressão de fronteira; `ReelixDbContext` passa de 362 para 71 linhas; nenhum `GET` de Ratings, Social e Users cria conta, perfil ou preferências.
- Negativas: mais idas ao banco por tela (o feed faz até 5 consultas pequenas em vez de uma; o perfil de amigo até 4); o desempate em memória depende da regra de ordem do `uuid` estar no código (`TimelinePosition`).
- Impacto: o ranking mensal de quem ligou o ranking deixou de responder 500 (a ordenação que o EF Core não traduzia saiu do SQL); é a única mudança de comportamento além da decisão Q8 (sem o sufixo `(Parameter '…')` nos 400 de Social). A spec `0021` pode transformar o mapa de DbSets em teste de arquitetura.
