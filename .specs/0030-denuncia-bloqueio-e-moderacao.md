# 0030 — Denúncia de conteúdo, bloqueio de pessoas e moderação administrativa

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** rascunho
- **Slug:** denuncia-bloqueio-e-moderacao
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30
- **Owner:** Usuário
- **Relacionados:** REELIX-010 (e REELIX-017, que depende dele); specs `0007` (avaliações e comentários), `0009` (social), `0006` (perfil), `0011` (gamificação), `0027` (conta desativada, exportação e exclusão), `0028` (produção e segredos), `0029` (links e convite); ADR 0018 (fronteiras por módulo); `Reelix.ArchitectureTests/Boundaries.cs`; `Reelix.Domain/Ratings/CommentVisibility.cs`; `Reelix.Domain/Users/ProfileDiscovery`; `CommentModerationWorker`

## 1. Escopo

### Dentro do escopo

- **Denunciar** (decisão do usuário, 2026-11-30): comentário público, perfil (nome de exibição, biografia e avatar) e avaliação com nota de outra pessoa. Motivo da lista fixa (spam ou propaganda, assédio ou ofensa, conteúdo impróprio, spoiler sem aviso, outro) e texto opcional de até 300 caracteres.
- **Bloquear pessoa**, nos dois sentidos: quem bloqueia não vê comentários, perfil, pedidos nem atividade da outra pessoa e vice-versa; a amizade é desfeita; desbloquear em Configurações → "Pessoas bloqueadas".
- **Moderação administrativa só pela API**, para o dono: endpoints protegidos por uma chave de administrador (segredo do servidor) para listar denúncias, ver uma denúncia e resolvê-la (ocultar o conteúdo ou descartar), sem tela de administração no app e sem ocultar automático por contagem.
- **Privacidade:** o denunciado nunca sabe quem denunciou; denúncias e bloqueios entram na exportação e na exclusão de conta da `0027`.
- **Abuso:** limite de denúncias por hora, denúncia duplicada tratada, nenhuma denúncia de conteúdo invisível ao denunciante.
- **UI mobile:** ação "Denunciar" no comentário, na avaliação e no perfil de outra pessoa; "Bloquear" no perfil e depois de denunciar; tela "Pessoas bloqueadas" em Configurações.
- Testes de backend, Jest e E2E; documentação (`ARCHITECTURE.md`, `BUSINESS.md`, `QA.md`, `OPERATIONS.md` para a chave de administrador); ADR.

### Fora do escopo

- Tela de administração no app, papéis de moderador e login de administrador (decisão do usuário: só API).
- Ocultar automático por quantidade de denúncias (decisão do usuário).
- Suspender ou excluir a conta denunciada (só o conteúdo é tratado; suspensão fica para quando houver caso real).
- Notificar o denunciante do resultado ou o denunciado da remoção.
- Denunciar mensagens, posts e reações (não existem; REELIX-017).
- Moderação de nomes de lista, títulos de catálogo e conteúdo de provedores.
- Apelação, prazos legais (SLA) e relatórios de transparência.
- Moderação automática nova (a fila de comentários existente continua como está).

## 2. Contexto

O app tem comentários públicos em títulos e episódios, perfis públicos com nome e biografia, avatares escolhidos de um conjunto fixo e atividade compartilhada entre amigos. Hoje a única proteção é a moderação automática de comentários (`CommentModerationWorker`, estados `Pending`, `Published` e `Blocked`). Não há como uma pessoa denunciar conteúdo, bloquear outra ou o dono agir sobre um relato. A Google Play exige denúncia e bloqueio de conteúdo de usuário em apps desse tipo, o que bloqueia a publicação. O REELIX-017 (posts e reações) também depende disto.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Qualquer pessoa que vê conteúdo de outra; o dono do produto, que trata as denúncias |
| Decisão ou ação que muda | A pessoa se protege (denuncia, bloqueia) sem sair do app; o dono recebe os relatos e age |
| Resultado esperado       | Conteúdo ofensivo pode ser relatado e escondido; pessoas bloqueadas somem da experiência nos dois sentidos |
| Métrica de sucesso       | Fluxos de denunciar e bloquear funcionam no app; 0 vazamento de identidade do denunciante; denúncia resolvida pela API oculta o conteúdo em ≤ 1 requisição |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Denunciar um comentário público de outra pessoa com motivo e texto opcional (≤ 300 caracteres) | Must | Given um comentário publicado e público de outra conta, When `POST /reports` com `targetType: comment`, `targetId` e `reason`, Then 201 com o id da denúncia, estado `open`; o motivo é um de `spam`, `harassment`, `inappropriate`, `spoiler`, `other`; texto maior que 300 → 400 |
| R2  | Denunciar o perfil de outra pessoa (nome, biografia e avatar) | Must | Given um perfil visível ao denunciante (`ProfileDiscovery.IsVisibleTo`), When `POST /reports` com `targetType: profile`, Then 201; Given perfil invisível, desativado, inexistente ou o próprio, Then 404 igual nos três casos (não revela o motivo) |
| R3  | Denunciar a avaliação com nota de outra pessoa quando ela é visível ao denunciante (hoje, nas atividades e avaliações compartilhadas entre amigos) | Must | Given uma avaliação visível ao denunciante, When `POST /reports` com `targetType: rating`, Then 201; Given não visível ou a própria, Then 404 |
| R4  | Denúncia só de conteúdo que o denunciante pode ver e que não é dele; mesma denúncia repetida é idempotente | Must | Given o mesmo denunciante, alvo e motivo, When denuncia de novo enquanto a anterior está aberta, Then 200 com a denúncia existente, sem duplicar; Given o próprio conteúdo, Then 404 |
| R5  | Limite de abuso: `POST /reports` com política nomeada de rate limit (10 por hora por conta) | Must | Given 11 denúncias na mesma hora, Then a 11ª responde 429 com `ProblemDetails`; teste na tabela de políticas |
| R6  | O denunciado nunca vê quem denunciou, quantas denúncias recebeu nem que há denúncia | Must | Given uma denúncia, Then nenhuma resposta de API ao denunciado (comentário, perfil, exportação) contém denunciante, contagem ou estado de denúncia; teste de contrato |
| R7  | Bloquear uma pessoa: `PUT /blocks/{accountId}` idempotente; desbloquear: `DELETE`; listar: `GET /blocks` | Must | Given outra conta ativa, When bloqueia, Then 204 e a pessoa aparece em `GET /blocks`; Given já bloqueada, Then 204 sem duplicar; Given a própria conta, inexistente ou desativada, Then 404; desbloquear remove; limite de 5 bloqueios por minuto |
| R8  | O bloqueio esconde nos dois sentidos: comentários, perfil, busca de pessoas, pedidos de amizade, atividade e feed, ranking, conquistas públicas e notificações sociais | Must | Given A bloqueou B, When A ou B lê qualquer uma dessas superfícies, Then o conteúdo e a pessoa da outra não aparecem; o perfil e as ações respondem 404 igual a "indisponível"; cada superfície tem teste (Postgres onde há consulta) |
| R9  | Bloquear desfaz a amizade e cancela pedidos pendentes entre as duas contas; desbloquear não a restaura | Must | Given amigos ou pedido pendente, When um bloqueia, Then a relação some nos dois lados; Given desbloqueio, Then continuam sem amizade e podem se buscar de novo, se os perfis permitirem |
| R10 | Bloquear é possível a partir do perfil e logo depois de denunciar; "Pessoas bloqueadas" em Configurações lista e desbloqueia | Must | Given o perfil de outra pessoa, Then há "Denunciar" e "Bloquear" no menu; Given a tela Pessoas bloqueadas, Then lista nome (ou "Usuário Reelix" se ela foi excluída) e "Desbloquear"; vazio mostra mensagem e orientação |
| R11 | Endpoints administrativos sob `/admin/reports` com chave de administrador (cabeçalho, comparada em tempo constante, segredo do servidor); sem chave ou errada → 401 sem corpo detalhado; desligados se a chave não estiver configurada | Must | Given `GET /admin/reports` sem chave, Then 401; com a chave certa, Then lista paginada por estado (`open`, `resolved`, `dismissed`), mais antigas primeiro; sem `Admin:ApiKey` configurada, o prefixo `/admin` não responde (404); a chave nunca aparece em log |
| R12 | Resolver uma denúncia pela API: `POST /admin/reports/{id}/resolve` com ação `hide` (oculta o conteúdo) ou `dismiss` | Must | Given denúncia de comentário, When `hide`, Then o comentário passa a `Blocked` (não aparece mais para ninguém, nem para o autor como publicado) e a denúncia vira `resolved`; Given perfil, When `hide`, Then nome, biografia e avatar voltam ao padrão neutro e o perfil deixa de ser descobrível; Given avaliação, When `hide`, Then o texto/nota deixa de ser visível a terceiros; `dismiss` apenas fecha a denúncia; ação repetida é idempotente |
| R13 | Auditoria das ações administrativas | Must | Given qualquer `resolve`, Then ficam registrados data, ação e denúncia (sem a chave nem dados do administrador) e não há como apagar a denúncia pela API |
| R14 | Exportação e exclusão de conta (`0027`) cobrem os dados novos | Must | Given a exportação, Then inclui as denúncias que a conta fez (motivo, alvo, data, texto) e os bloqueios que ela fez, nunca denúncias contra ela; Given exclusão definitiva, Then os bloqueios da conta (feitos e recebidos) são apagados e as denúncias feitas por ela perdem o vínculo com a conta (anonimizadas) |
| R15 | Retenção: denúncia resolvida ou descartada é apagada 12 meses depois; denúncia aberta fica até ser tratada | Should | Given uma denúncia resolvida há mais de 12 meses, Then um job periódico a remove; teste com relógio falso |
| R16 | App: "Denunciar" em comentário, avaliação e perfil abre uma folha com os motivos, texto opcional e confirmação; sucesso mostra "Denúncia enviada. Obrigado." e oferece "Bloquear também" | Must | Given o comentário de outra pessoa, When toca em Denunciar, escolhe um motivo e envia, Then toast de sucesso; falha de rede mostra erro com tentar de novo; 429 mostra "Você enviou muitas denúncias. Tente de novo mais tarde."; Jest e E2E |
| R17 | O app esconde ao bloquear sem recarregar tudo: comentários, perfil e atividade da pessoa bloqueada somem das listas já abertas | Must | Given um comentário na tela, When a pessoa é bloqueada, Then ele some da lista e as consultas de Social são invalidadas; Jest |
| R18 | Segredo e operação documentados: como gerar e configurar `Admin__ApiKey` no Railway, como chamar os endpoints e rotacionar a chave | Must | Given `OPERATIONS.md`, Then os passos estão descritos; a chave só existe como variável do servidor (nunca em `EXPO_PUBLIC_*`) |
| R19 | Fronteiras de módulo: o novo conjunto de tabelas (denúncias e bloqueios) tem dono, e os outros módulos consultam bloqueios por uma porta, sem ler tabela alheia | Must | Given os testes de arquitetura, Then `EveryTable_HasAnOwnerModule` e as regras de fronteira passam; Ratings, Social, Users e Gamification obtêm bloqueios por porta |

## 5. Fluxos e estados

- **Denunciar:** menu do item → folha "Denunciar" (motivos em lista, campo opcional, "Enviar denúncia") → carregando no botão → sucesso (toast e "Bloquear também") ou erro (inline com tentar de novo; 429 com mensagem própria). Cancelar fecha sem enviar.
- **Bloquear:** menu "Bloquear" → confirmação ("Você e Ana deixarão de ver o conteúdo um do outro. A amizade, se houver, será desfeita.") → sucesso (toast, listas atualizadas) ou erro. Reversível em Configurações → Pessoas bloqueadas.
- **Pessoas bloqueadas:** lista (carregando em esqueleto, vazio "Você não bloqueou ninguém.", erro com tentar de novo); "Desbloquear" sem confirmação.
- **Administração (API):** `GET /admin/reports?status=open` → ler uma denúncia com o conteúdo denunciado (texto do comentário ou dados do perfil) → `resolve` com `hide` ou `dismiss`. Sem chave: 401.
- **Conteúdo oculto:** comentário bloqueado deixa de aparecer a terceiros; o autor vê o aviso de comentário removido (comportamento já existente para `Blocked`).
- **Sucesso parcial:** denúncia enviada mas "Bloquear também" falha → a denúncia vale e o erro do bloqueio aparece à parte.
- **Cancelamento/retry:** reenviar a mesma denúncia é idempotente (R4).

## 6. Acceptance Criteria

- [ ] Given um comentário público de outra pessoa, When denuncio com motivo, Then 201 e o comentário continua visível até o dono agir.
- [ ] Given perfil privado, desativado ou inexistente, When denuncio ou abro o perfil, Then 404 igual.
- [ ] Given A bloqueou B, Then nenhum dos dois vê o conteúdo, o perfil, os pedidos ou a atividade do outro e eles não são mais amigos.
- [ ] Given a chave de administrador, When resolvo `hide` numa denúncia de comentário, Then o comentário some para todos e a denúncia fica `resolved`; sem a chave, 401.
- [ ] Given o denunciado, Then nenhuma resposta revela quem denunciou nem que há denúncia.
- [ ] Given a exportação e a exclusão de conta, Then cobrem denúncias feitas e bloqueios como descrito em R14.
- [ ] Given `dotnet test`, `scripts/coverage-gate.py --min 97`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run design:audit` e `npm run test:e2e`, Then passam.

## 7. O que fazer

1. Testes primeiro (domínio, casos de uso, contrato de privacidade, Postgres para os filtros de bloqueio, Jest, E2E).
2. Domínio e dados: denúncia, bloqueio, motivos, estados; migration; dono das tabelas em `Boundaries.cs`.
3. Casos de uso e endpoints (um por fluxo, um handler por endpoint): denunciar, bloquear, desbloquear, listar bloqueios; administração (listar, ver, resolver) com a chave.
4. Porta de bloqueios consumida por Ratings, Social, Users e Gamification; ações de moderação por porta nos módulos donos do conteúdo (ocultar comentário, neutralizar perfil, ocultar avaliação).
5. Exportação, exclusão e retenção (`0027`).
6. Mobile: folha de denúncia, ações nos itens, perfil, tela Pessoas bloqueadas, invalidação de cache.
7. Docs, runbook da chave, ADR.

## 8. O que não fazer

- Não revelar o denunciante, a contagem ou o estado de denúncias a ninguém além do dono pela API administrativa.
- Não criar tela de administração nem papéis no app; não ocultar conteúdo automaticamente por contagem.
- Não guardar a chave de administrador no repositório, no app ou em log; não aceitar a chave em query string.
- Não ler tabela de outro módulo (usar portas); não editar migration já aplicada.
- Não colocar texto de denúncia, motivo, nome ou conteúdo denunciado em log.
- Não permitir que o bloqueio vaze o fato de ele existir à pessoa bloqueada (respostas iguais às de "indisponível").

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Risco       | Bloqueio exige filtrar muitas superfícies (comentários, perfil, busca, pedidos, atividade, feed, ranking, conquistas, notificações); esquecer uma vaza conteúdo | Lista explícita em R8 com teste por superfície; porta única de bloqueios |
| Risco       | Abuso: denúncias em massa para silenciar alguém | Sem ocultar automático; rate limit; só o dono decide; denúncia duplicada idempotente |
| Risco       | Chave de administrador vazada dá poder de ocultar conteúdo | Segredo só no servidor, comparação em tempo constante, rotação documentada, endpoints desligados sem a chave; sem tela de administração |
| Risco       | Perfil ocultado por moderação reaparece se a pessoa editar o perfil de novo | Definir na implementação se o perfil ocultado fica marcado até o dono liberar (pergunta aberta) |
| Dependência | Spec `0027` (exportação, exclusão, contas desativadas) e fronteiras de módulo (ADR 0018) | Estender os contribuidores de dados por módulo; testes de arquitetura |
| Dependência | Ambiente de produção e `Admin__ApiKey` configurada para operar de fato (spec `0028`) | Passos manuais do dono no runbook |
| Dependência | Política de privacidade e termos de uso (texto jurídico) para a loja | Pendência do usuário, fora do código |

## 10. Resultado

- **Comando/verificação:** `dotnet test Reelix.sln` (incluindo Postgres), `scripts/coverage-gate.py --min 97`, gates do mobile e `npm run test:e2e`; chamada manual dos endpoints administrativos com a chave de teste.
- **Evidência esperada:** testes verdes; denunciar, bloquear e resolver funcionando de ponta a ponta no E2E; capturas das telas novas.
- **Comportamento observável:** no app há Denunciar e Bloquear; o dono lista e resolve denúncias pela API e o conteúdo some.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Premissa: "avaliação com nota" denunciável = a avaliação que outra pessoa compartilha com amigos (atividades e avaliações compartilhadas); notas agregadas e avaliações privadas não são denunciáveis. Utilidade baixa, pois a nota em si raramente ofende; confirmar se vale manter (R3) | R3 | Não | Usuário |
| Premissa: módulo novo `Moderation` (ou nome equivalente) dono das tabelas de denúncias e bloqueios; os outros módulos consultam bloqueios por uma porta, como `IInactiveAccountDirectory` | R19 | Não | Implementação (ADR) |
| Premissa: `hide` de perfil devolve nome, biografia e avatar ao padrão e tira o perfil da descoberta; se a pessoa edita de novo, o perfil só reaparece depois de nova ação do dono | R12 | Não | Usuário |
| Premissa: motivos fixos `spam`, `harassment`, `inappropriate`, `spoiler`, `other`; texto opcional ≤ 300 caracteres | R1 | Não | Usuário |
| Premissa: limite de 10 denúncias por hora e 5 bloqueios por minuto por conta | R5, R7 | Não | Usuário |
| Premissa: retenção de 12 meses para denúncias fechadas | R15 | Não | Usuário |
| Premissa: a chave de administrador vai em um cabeçalho dedicado (`X-Admin-Key`) e é uma variável do servidor (`Admin__ApiKey`) | R11, R18 | Não | Implementação |
| Pergunta: o dono quer ser avisado de novas denúncias (e-mail, push)? Sem isso, precisa consultar `GET /admin/reports` | Operação | Não | Usuário |
| Dependência: política de privacidade e termos de uso publicados antes da loja | Lançamento | Sim, para o lançamento | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-30 | Criação | Quiz do usuário: alvos comentário, perfil e avaliação; motivos fixos; bloqueio nos dois sentidos; moderação só pela API com chave de administrador |
