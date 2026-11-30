# 0027 — Ciclo de vida da conta: exportar e excluir os dados

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** concluída (2026-11-30)
- **Slug:** ciclo-de-vida-da-conta-exportar-e-excluir
- **Data:** 2026-11-29
- **Atualizado em:** 2026-11-29
- **Owner:** Usuário (decisões de 2026-11-29: anonimizar, 14 dias para desistir, exportação em JSON, confirmação por senha)
- **Relacionados:** REELIX-008 (`ARCHITECTURE.md` §6.3); `BUSINESS.md` §6 (fase 4); ADR 0003 (JWT Supabase), ADR 0007 (outbox social), ADR 0018 (fronteiras por port do dono); `ARCHITECTURE.md` §4.2; specs `0001` (autenticação), `0013` a `0016` (casos de uso por módulo), `0020` (telas), `0023` (E2E)

## 1. Escopo

### Dentro do escopo

- **Exportar meus dados:** a pessoa autenticada baixa um arquivo JSON com tudo o que o Reelix guarda sobre ela (perfil, preferências, favoritos, Quero assistir, listas, histórico, avaliações, comentários, amizades, notificações, conquistas).
- **Excluir minha conta com 14 dias para desistir:** a pessoa confirma com a senha; a conta fica **desativada** por 14 dias (invisível para os outros, sem uso do app) e, passado o prazo, é **apagada de vez**. Entrar de novo dentro do prazo mostra "Sua conta será excluída em <data>" com "Cancelar exclusão".
- **Anonimização:** na exclusão definitiva, avaliações e comentários **públicos** ficam como "Usuário Reelix" (sem nome, avatar nem vínculo com a conta); todo o restante pessoal é apagado; o usuário do Supabase Auth é removido.
- Tela "Conta e dados" em Configurações com as duas ações; tela de conta em exclusão; job agendado que executa a exclusão definitiva.
- Testes (xUnit, Jest, E2E), documentação, ADR.

### Fora do escopo

- Exportação por e-mail, CSV ou formatos além do JSON; exportação em segundo plano para contas gigantes.
- Excluir ou anonimizar backups do banco (política de retenção de infraestrutura, REELIX-016).
- Login por link mágico ou provedores sociais (o app só tem e-mail e senha).
- Moderação, denúncias e retenção legal de conteúdo (REELIX-010).
- Recuperar a conta depois da exclusão definitiva.
- Notificar amigos de que a conta foi excluída.

## 2. Contexto

Hoje não existe nenhum caminho para a pessoa sair do Reelix nem levar seus dados: `ARCHITECTURE.md` lista "exclusão/exportação de conta" como inexistente e o REELIX-008 está como "aguardando decisão" (prioridade alta). Google Play e App Store exigem exclusão de conta dentro do app para publicar, e a LGPD dá ao titular o direito de acessar e eliminar seus dados.

Estado do código (2026-11-29): `UserAccount` (`Id`, `SupabaseUserId`, `CreatedAt`) é a raiz; tracking, favoritos, Quero assistir, listas, preferências, perfil, notificações, dispositivos, conquistas e gamificação já têm chave estrangeira em cascata para a conta; avaliações e comentários também cascateiam, o que **apagaria** o conteúdo em vez de anonimizar. Amizades e o outbox `social_events` (ADR 0007) ligam duas contas. O Supabase Auth guarda e-mail e senha; o backend só valida o JWT e nunca usou a chave `service_role`.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Toda pessoa com conta (e a loja que revisa o app) |
| Decisão ou ação que muda | A pessoa pode levar os dados embora e sair do app sozinha, com chance de se arrepender |
| Resultado esperado       | Exclusão e exportação completas, auditáveis e sem deixar dado pessoal para trás |
| Métrica de sucesso       | 0 linhas pessoais da conta no banco e 0 usuário no Supabase depois da exclusão definitiva (teste de integração); exportação contém todas as seções (teste de contrato) |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | `GET /api/v1/account/export` devolve um JSON (anexo, `Cache-Control: no-store`) com as seções: conta (id, criada em), perfil, preferências e gêneros, favoritos, Quero assistir, listas e seus títulos, histórico, avaliações, comentários, amizades (estado, data e nome de exibição do outro), notificações, conquistas e preferências de gamificação; sem tokens de push, sem segredos e sem dados de outras pessoas além do nome de exibição dos amigos | Must | Given uma conta com dados em todos os módulos, When exporta, Then o JSON traz todas as seções e os dados são só da conta; Given outra conta, Then nada dela aparece |
| R2  | A exportação é por conta autenticada, limitada a 3 por hora e nunca expõe outra conta | Must | Given a 4ª chamada na hora, Then 429 com mensagem em pt-BR; Given um token de outra conta, Then só os dados dela |
| R3  | `POST /api/v1/account/deletion` agenda a exclusão para 14 dias depois (premissa: relógio do servidor, `TimeProvider`); exige autenticação **recente**: o JWT emitido há no máximo 5 minutos (`iat`) | Must | Given um JWT com mais de 5 min, When agenda, Then 401 `recent_login_required`; Given um JWT novo, Then 202 com a data prevista; repetir é idempotente |
| R4  | O app confirma a identidade pedindo a senha e refazendo o login no Supabase (`signInWithPassword`) imediatamente antes de chamar a API; senha errada não agenda nada | Must | Given senha errada, When confirma, Then mensagem inline "Senha incorreta" e nenhuma chamada de exclusão; Given senha certa, Then a exclusão é agendada |
| R5  | Conta com exclusão agendada fica **desativada**: some para os outros (perfil, buscas, amizades, atividade, ranking) e a API recusa tudo (403 `account_pending_deletion`) exceto `GET /auth/me`, `POST /account/deletion/cancel` e `GET /account/export` | Must | Given uma conta agendada, When outra conta abre o perfil dela, Then "Perfil indisponível"; When ela mesma chama `GET /api/v1/tracking/history`, Then 403 |
| R6  | `POST /api/v1/account/deletion/cancel` reativa a conta dentro do prazo e tudo volta como estava | Must | Given a conta agendada há 3 dias, When cancela, Then a API volta a responder e o perfil reaparece; depois do prazo (conta já apagada), Then não há o que cancelar |
| R7  | `GET /api/v1/auth/me` informa `deletionScheduledFor` (ou nulo); o app, ao ver a data, mostra a tela "Sua conta será excluída em <data>" com "Cancelar exclusão", "Exportar meus dados" e "Sair" | Must | Given uma conta agendada, When abre o app, Then só essa tela aparece (nenhuma aba) |
| R8  | Exclusão definitiva por um job agendado (`BackgroundService`, `TimeProvider`, ciclo de 1 hora): para cada conta com prazo vencido apaga os dados pessoais, anonimiza o conteúdo público, remove o usuário no Supabase Auth e marca a conta como apagada; é idempotente e retomável (falha em um passo não perde a conta, tenta no próximo ciclo) | Must | Given uma conta vencida, When o job roda, Then os critérios de R9 a R11 valem; Given o Supabase indisponível, Then a conta continua pendente e o job registra o erro sem derrubar o host |
| R9  | **Apagado de vez:** perfil, preferências, gêneros, favoritos, Quero assistir, listas, histórico, notificações e dispositivos, conquistas e gamificação, amizades (nos dois lados), eventos sociais gerados por ela e notificações de outras contas que falam dela | Must | Given a conta apagada, When consulta cada tabela por `account_id`, Then 0 linhas pessoais; os amigos deixam de vê-la em listas e feeds |
| R10 | **Anonimizado:** avaliações e comentários **públicos** permanecem, sem nome, avatar nem vínculo com uma pessoa: a conta vira uma **lápide** (sem perfil, `SupabaseUserId` nulo) e o autor aparece como "Usuário Reelix", o mesmo nome anônimo de autores com perfil privado; avaliações e comentários **privados** (a audiência é só `Private` ou `Public`; ninguém além da pessoa os lê) são apagados | Must | Given um comentário público e um privado, When a conta é apagada, Then o público aparece como "Usuário Reelix" para quem o lê e o privado não existe; as médias de notas não mudam |
| R11 | O usuário do Supabase Auth é removido pela API de administração (`DELETE /auth/v1/admin/users/{id}`) por um adaptador de infraestrutura atrás de um port; a chave `service_role` vive só no servidor (configuração `Supabase:ServiceRoleKey`), nunca no app nem em log | Must | Given a configuração, Then o adaptador usa a chave só no servidor; Given o E2E host, Then o adaptador é um dublê local (nenhuma chamada externa) |
| R12 | Tela "Conta e dados" em Configurações com "Exportar meus dados" (compartilha ou baixa o JSON) e "Excluir minha conta" (explica os 14 dias e a anonimização, pede a senha em `ConfirmDialog`); texto avisa que comentários públicos permanecem anônimos e que dá para apagá-los antes em Minhas avaliações | Must | Given Configurações, Then os dois atalhos existem; o fluxo de exclusão não dispara sem a senha; o texto cita o prazo e a anonimização |
| R13 | Fronteiras respeitadas (ARCHITECTURE §4.2, testes de arquitetura da `0021`): cada módulo expõe ao Users um port de exportação e um de eliminação dos próprios dados; nenhum módulo lê tabela de outro | Must | Given `dotnet test backend/Reelix.ArchitectureTests`, Then 26+ regras verdes com allowlist vazia |
| R14 | Privacidade em logs e erros: nenhum e-mail, senha, token ou conteúdo exportado em log; erros em pt-BR sem detalhe interno | Must | Given os testes do job e dos endpoints, Then nenhum log contém e-mail, senha, JWT nem a chave `service_role` |
| R15 | Nova migration (não editar as aplicadas) para `DeletionRequestedAt`, `DeletionScheduledFor`, `PurgedAt` e `SupabaseUserId` anulável com índice único que aceita nulos | Must | Given a migration, Then o script idempotente do CI gera sem erro e o `Down` existe |
| R16 | Documentação e testes: `ARCHITECTURE.md` (REELIX-008 concluído), `BUSINESS.md`, `QA.md`, `TESTING.md`, `DESIGN.md` (tela nova), ADR, manifesto e capturas das telas novas | Must | `design:audit` passa; docs sem a frase "exclusão/exportação de conta não existem" |

## 5. Fluxos e estados

- **Exportar (feliz):** Configurações → Conta e dados → "Exportar meus dados" → arquivo JSON compartilhado (nativo) ou baixado (web) → toast "Seus dados foram exportados".
- **Excluir (feliz):** "Excluir minha conta" → diálogo explica (14 dias, anonimização, comentários públicos permanecem anônimos) → senha → "Excluir minha conta" → a sessão continua e o app mostra a tela "Sua conta será excluída em <data>".
- **Desistir:** na tela de conta em exclusão → "Cancelar exclusão" → toast "Exclusão cancelada" → Início.
- **Vazio:** conta nova exporta um JSON com seções vazias (nunca erro).
- **Carregando:** botões com `loading` (exportar, excluir, cancelar); a tela de conta em exclusão carrega com o esqueleto do app.
- **Erro:** senha errada (inline: "Senha incorreta."); sem rede ou falha da API (toast + "Tentar novamente"); limite de exportações (toast "Você exportou várias vezes. Tente de novo em uma hora."); login recente exigido (o app refaz o login com a senha e repete uma vez).
- **Sucesso parcial:** exclusão definitiva com falha no Supabase: a conta continua desativada e o job repete no próximo ciclo; nada fica pela metade visível para a pessoa.
- **Cancelamento/retry:** o diálogo de exclusão tem "Cancelar"; repetir agendar ou cancelar é idempotente.

## 6. Acceptance Criteria

- [ ] Given uma conta com dados em todos os módulos, When exporta, Then o JSON traz todas as seções e só dados dela.
- [ ] Given uma senha errada, When confirma a exclusão, Then nada é agendado e aparece "Senha incorreta".
- [ ] Given um JWT com mais de 5 minutos, When agenda a exclusão, Then 401 `recent_login_required`.
- [ ] Given uma conta agendada, Then os outros não a veem e a API só responde me, cancelar e exportar.
- [ ] Given o cancelamento dentro do prazo, Then a conta volta como estava.
- [ ] Given o prazo vencido e o job, Then dados pessoais apagados, conteúdo público anônimo, amizades e eventos removidos, usuário do Supabase removido.
- [ ] Given o Supabase indisponível, Then a conta segue pendente e o host não cai.
- [ ] Given `dotnet test`, `npm run test:coverage`, `npm run lint`, `npx tsc --noEmit`, `npm run design:audit` e `npm run test:e2e`, Then passam, com o piso de cobertura do backend mantido.

## 7. O que fazer

1. Migration e domínio (`UserAccount`: agendar, cancelar, lápide).
2. Portas por módulo (exportar e eliminar os próprios dados) e casos de uso no Users/Authentication, um handler por endpoint.
3. Adaptador de remoção no Supabase (port, adaptador HTTP, dublê no E2E host); configuração `Supabase:ServiceRoleKey`.
4. Endpoints e bloqueio de conta desativada (um ponto só, no pipeline de autenticação).
5. Job de exclusão definitiva com `TimeProvider` e testes com relógio falso.
6. Mobile: tela "Conta e dados", diálogo com senha, tela de conta em exclusão, exportação; Jest.
7. E2E (exportar, excluir com senha simulada, desistir, conta desativada); capturas, docs e ADR.

## 8. O que não fazer

- Não usar a chave `service_role` fora do servidor nem registrá-la em log, `appsettings` versionado ou no app.
- Não apagar comentários públicos nem avaliações (anonimizar); não ler tabela de outro módulo para exportar ou eliminar.
- Não confiar em id enviado pelo cliente: a conta vem do `sub` do JWT.
- Não editar migration já aplicada; não aplicar migration em ambiente compartilhado sem revisão.
- Não incluir tokens de push, e-mail de terceiros ou segredos na exportação.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Dependência | Chave `service_role` do Supabase de desenvolvimento no servidor (User Secrets), para a remoção real | Não bloqueia a implementação (E2E usa dublê); a validação com o Supabase real fica para quando a chave existir |
| Risco       | Anonimizar mantém texto que a pessoa escreveu (pode conter dado pessoal) | Aviso na tela e atalho para apagar comentários antes; política registrada no ADR |
| Risco       | Exclusão definitiva é irreversível | 14 dias de prazo, senha recente, diálogo explícito, teste de integração com dados em todos os módulos |
| Risco       | Compartilhar um JSON grande pelo `Share` do React Native pode estourar o limite do Android | Exportação limitada em tamanho e testada; se passar, trocar por arquivo (`expo-file-system` + `expo-sharing`) em outra spec |
| Risco       | O job apagar conta errada | Só contas com `DeletionScheduledFor` vencida e `PurgedAt` nulo; teste com relógio falso nos dois lados do prazo |
| Dependência | Fronteiras da `0021` | Um port por módulo; testes de arquitetura continuam verdes |

## 10. Resultado

- **Comando/verificação:** `dotnet test Reelix.sln -c Release` (com Docker), `python3 scripts/coverage-gate.py --min 97 ...`, `npm run test:coverage`, `npm run design:audit`, `npm run test:e2e`.
- **Evidência esperada:** testes de integração mostram 0 linhas pessoais e conteúdo anônimo depois do job; E2E cobre exportar, excluir, desistir e conta desativada; migration gerada no script idempotente.
- **Comportamento observável:** em Configurações a pessoa exporta seus dados e agenda a exclusão com a senha; durante os 14 dias só vê a tela de conta em exclusão; depois, a conta e o usuário no Supabase não existem e os comentários públicos aparecem como "Usuário Reelix".

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Decisões do usuário (2026-11-29): anonimizar; 14 dias para desistir; exportação em JSON; confirmação por senha | R3 a R10 | — | Usuário (fechado) |
| Premissa (revista na implementação): o modelo só tem audiência `Private` e `Public`; privados são apagados, públicos ficam anônimos como "Usuário Reelix" (nome anônimo que o app já usa), em vez de um rótulo novo "Usuário removido" | R10 | Não | Usuário |
| Premissa: a exportação inclui o nome de exibição dos amigos (já visível para a pessoa no app), nunca e-mail nem outros dados deles | R1 | Não | Usuário |
| Premissa: no app, exportar usa o `Share` do React Native (nativo) e um download (web), sem dependência nova; arquivo `reelix-meus-dados-<data>.json` | R12 | Não | Tech lead |
| Premissa: login recente = JWT emitido há até 5 minutos; o app refaz o login com a senha antes de agendar | R3, R4 | Não | Tech lead |
| A chave `service_role` do Supabase de desenvolvimento precisa ser colocada nos User Secrets para testar a remoção real | R11 | Não para implementar; sim para validar com o Supabase real | Usuário |
| Premissa: ciclo do job de 1 hora; conta desativada some de buscas, amizades e ranking imediatamente | R5, R8 | Não | Tech lead |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-29 | Criação do rascunho com as quatro decisões do quiz | Próxima etapa de desenvolvimento (REELIX-008) escolhida pelo usuário |
| 2026-11-30 | Confirmada pelo usuário e em implementação. O modelo só tem audiência `Private`/`Public`: privados apagados, públicos anônimos como "Usuário Reelix"; conta desativada escondida via `IUserProfileDirectory` e filtros nas listas | Código lido na implementação |
| 2026-11-30 | Implementada: backend (917 testes, cobertura 97,45%), mobile (110 Jest), E2E (31) e docs; ADR 0024 e plano `0027`. Pendente: validar a remoção real no Supabase de desenvolvimento (chave `service_role` nos User Secrets) e o fluxo no APK nativo | Plano `.plans/0027-ciclo-de-vida-da-conta-plan.md` |
