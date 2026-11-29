# 0020 — Testes de arquitetura com Mono.Cecil e gates de teste do backend

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0021` (`.specs/0021-testes-backend-arquitetura-e-cobertura.md`, R5, R6, R10, R13) e plano `.plans/0021-testes-backend-arquitetura-e-cobertura-plan.md`; complementa o ADR 0009 (Testcontainers) e o ADR 0012 (caso de uso por fluxo, handler por endpoint)

## Contexto

Depois das specs `0013` a `0016`, o backend segue o `ARCHITECTURE.md` §4.2 (camadas, um caso de uso por fluxo, handler 1:1, `TimeProvider`, fronteiras por port do dono), mas nada impedia a regressão: a verificação era revisão humana e o script de auditoria da skill `refactor-slices`, que lê texto. Também faltavam: separar testes que exigem Docker, um piso de cobertura no CI e um backend determinístico para o E2E da `0023`. A spec pede uma biblioteca de arquitetura que rode em `net10.0`, com licença compatível, manutenção recente e capaz de expressar uma regra de **chamada** (não usar `DateTime.UtcNow`), além de regras de tipo.

## Decisão

1. **Projeto `backend/Reelix.ArchitectureTests`** (xUnit, sem Docker, referenciando só os quatro assemblies de produção) com um analisador próprio sobre **Mono.Cecil 0.11.6** (MIT, publicado em 2024-10-02, `netstandard2.0`). O analisador lê o IL compilado e junta, por tipo de topo (incluindo lambdas e máquinas de estado aninhadas), os tipos usados em assinaturas, atributos e operandos de IL e os métodos chamados. A compatibilidade com `net10.0` está provada pelos 26 testes verdes.
2. **A camada vem do namespace**, não do assembly. Isso permite sondas (`Probes/ArchitectureProbes.cs`): cada regra tem um tipo no próprio projeto de teste que a viola de propósito, e um teste exige que a regra o reporte. Uma regra que deixe de enxergar violações reprova.
3. **Nove regras**: Domain isolado; Application sem EF Core, Infrastructure, Api, `System.Net.Http` e `HttpStatusCode`; Infrastructure sem Api; contratos, handlers e endpoints da Api sem tipos de Domain; handler com exatamente um caso de uso; Domain e Application sem relógio do sistema; `*Service` com até 5 métodos públicos; módulo lendo só os próprios `DbSet`; módulo usando outros só por ports.
4. **Fronteira de módulo como no §4.2**: violação é ler tabela (`DbSet`) de outro módulo ou usar repositório/adaptador de outro módulo. Tipos do dono que chegam pelo port do dono e chaves estrangeiras nas configurações EF não são violação. O mapa tabela → dono fica em `Boundaries.cs`; E1 (outbox `social_events`, ADR 0007) é exceção permanente; tabela nova sem dono reprova.
5. **Allowlist temporária separada das exceções permanentes**: cada entrada tem regra, tipo, detalhe, motivo e a spec que a remove; entrada obsoleta reprova; ao fim da `0016` ela está vazia.
6. **Gates de teste do backend**: `[Trait("Category", "Integration")]` em todo teste com contêiner; job `backend` do CI em passos (build, arquitetura, unidade, integração, piso de cobertura); cobertura com `coverlet.collector` (já instalado) e `scripts/coverage-gate.py` (biblioteca padrão do Python do runner), piso = medição arredondada para baixo (97%).
7. **Host de E2E** (`backend/Reelix.E2EHost`): `WebApplicationFactory<Program>` com `UseKestrel` (disponível no `Microsoft.AspNetCore.Mvc.Testing` 10.0.13), em vez de alterar `Program.cs` ou usar hosting startup. O host troca só banco, JWT e catálogo; os endereços de provedor ficaram configuráveis com trava fora de `Development`/`Testing`.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| NetArchTest.Rules 1.3.2 | API fluente conhecida | Última publicação em 2021; regras só de tipo (não expressa "não chama `UtcNow`"); também usa Cecil por baixo | A regra de relógio exigiria Cecil direto de qualquer forma |
| ArchUnitNET (xUnit) | Mantido (2026), expressivo, inclui chamadas de método | Dependência maior, DSL própria, regras de fronteira por tabela ainda exigiriam código próprio | Ganho pequeno sobre um analisador de ~200 linhas sob nosso controle |
| `System.Reflection.Metadata` direto | Nenhum pacote novo | Decodificar IL e assinaturas à mão (tabela de opcodes, tokens genéricos) | Muito código para manter; Cecil faz isso e é estável |
| Projetos de teste separados para unidade e integração | Separação física | Duplicaria suporte e fábricas; a spec premissa prefere `Trait` | `Trait` filtra igual, com um projeto só |
| `coverlet.msbuild` com `Threshold` | Piso dentro do `dotnet test` | Não soma duas execuções (unidade e integração) num número só; troca o coletor já instalado | O script soma os relatórios e publica o resumo no job |

## Consequências

- Positivas: violação de camada, de handler, de relógio ou de fronteira reprova o PR no primeiro passo do job; os testes sem Docker rodam com um filtro; a cobertura não cai em silêncio; a `0023` tem um backend que sobe com um comando, sem rede externa.
- Negativas: o analisador é código nosso (precisa de manutenção quando surgir um padrão de IL novo); as regras dependem de convenções de nome (`*Handler`, `*UseCase`, `*Repository`, `Contracts/`); o piso de 97% tem margem pequena (medição 97,24%) e deve subir com a medição, nunca baixar para aprovar um PR.
- Impacto em código, operação e time: dois pacotes de teste novos (`Mono.Cecil` 0.11.6 e `Microsoft.Extensions.TimeProvider.Testing` 10.10.0) e um de produção (`Microsoft.Extensions.Hosting.Abstractions` 10.0.13, para a trava de ambiente dos endereços); os workers passam o `TimeProvider` já registrado ao `Task.Delay` (mesmos intervalos); `TESTING.md`, `QA.md`, `AGENTS.md`, `DEVELOPMENT.md` e `ARCHITECTURE.md` descrevem os comandos.
