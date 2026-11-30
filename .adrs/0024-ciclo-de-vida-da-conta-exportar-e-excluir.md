# 0024 — Ciclo de vida da conta: exportar e excluir com prazo e anonimização

- **Status:** aceito
- **Data:** 2026-11-30
- **Origem:** spec `0027` (`.specs/0027-ciclo-de-vida-da-conta-exportar-e-excluir.md`), plano `.plans/0027-ciclo-de-vida-da-conta-plan.md` e REELIX-008; usa as fronteiras do ADR 0018 e o outbox do ADR 0007

## Contexto

O app não tinha caminho para a pessoa levar os dados nem sair do Reelix, o que as lojas (Google Play e App Store) exigem e a LGPD garante ao titular. O usuário decidiu em 2026-11-30: anonimizar comentários e avaliações públicos, 14 dias para desistir, exportação em JSON e confirmação por senha. O backend é um monólito modular com fronteiras testadas (`Reelix.ArchitectureTests`): nenhum módulo lê a tabela de outro, e a identidade (e-mail e senha) mora no Supabase Auth.

## Decisão

1. **Exclusão em duas fases.** Agendar (`POST /account/deletion`) desativa a conta por 14 dias; um `BackgroundService` de hora em hora (`AccountPurgeWorker`, com `TimeProvider`) executa a exclusão definitiva das contas vencidas. Cancelar (`POST /account/deletion/cancel`) reativa tudo dentro do prazo.
2. **Confirmação por login recente.** O app pede a senha, refaz `signInWithPassword` no Supabase e só então chama a API; o servidor aceita agendar só com JWT emitido há até 5 minutos (`iat`), o que prova a senha sem o backend vê-la.
3. **Desativada = invisível e inutilizável.** Um middleware (`ActiveAccountMiddleware`) responde 403 `account_pending_deletion` a tudo, exceto `GET /auth/me` e as rotas de conta; para os outros, o diretório de perfis (Users) omite contas desativadas e as listas de amigos, pedidos e o ranking as filtram, pela porta `IInactiveAccountDirectory` que o Authentication expõe.
4. **Cada módulo cuida dos seus dados.** `IAccountDataContributor` (definido pelo Authentication, implementado em cada módulo) exporta e elimina só as tabelas do próprio módulo; o orquestrador (`PurgeDeletedAccountsUseCase`) não lê tabela alheia. Ordem de eliminação por `Order` (Notifications antes de Social, porque encontra as notificações sobre a conta pelo outbox de eventos).
5. **Lápide em vez de exclusão da linha.** A linha de `user_accounts` permanece sem perfil e com `SupabaseUserId` nulo; avaliações e comentários **públicos** continuam ligados a ela e aparecem como "Usuário Reelix" (o nome anônimo que o app já usa para autores sem perfil público); os **privados** (a audiência do modelo é só `Private` ou `Public`) são apagados.
6. **Ordem do job: identidade primeiro.** Remove o usuário no Supabase Auth (`DELETE /auth/v1/admin/users/{id}`, 404 conta como removido) e só então apaga os dados e marca a lápide numa transação; assim ninguém entra e cancela com os dados sendo apagados, e cada passo pode ser repetido. A chave `service_role` fica só na configuração do servidor.
7. **Exportação síncrona em JSON,** `Cache-Control: no-store`, 3 por hora, sem tokens de push nem dados de terceiros além do nome de exibição dos amigos. No app: download no web, `Share` do React Native no nativo.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Apagar a conta na hora | Simples | Sem volta se foi engano | O usuário escolheu 14 dias para desistir |
| Apagar tudo, inclusive comentários e avaliações | "Limpo" para a LGPD | Respostas e médias de outros perdem contexto | O usuário escolheu anonimizar |
| Cascata do banco ao apagar a linha de `user_accounts` | Nenhum código por módulo | Apagaria também o conteúdo público; esconde o que cada módulo faz | Perderia a anonimização |
| Orquestrador lendo todas as tabelas | Um lugar só | Quebra as fronteiras de módulo (ADR 0018) | Os testes de arquitetura reprovariam |
| Confirmar só com diálogo ou digitando "EXCLUIR" | Menos atrito | Não prova que é o dono da conta | O usuário escolheu a senha |
| Verificar a senha no backend | Sem dependência do `iat` | O backend não conhece a senha (Supabase) | Re-login no Supabase + `iat` recente prova o mesmo |
| Remover o Supabase por último | Menos chamadas externas em falha | Janela em que o usuário entra e cancela durante a exclusão | Identidade primeiro fecha a janela |
| Exportar por e-mail | Não cabe no limite do `Share` | Exige serviço de e-mail inexistente | Fora do escopo; revisitar se o JSON crescer |

## Consequências

- Positivas: o app cumpre o requisito das lojas e da LGPD; testes de integração com PostgreSQL provam o resultado (0 linhas pessoais, conteúdo público anônimo, notificações de terceiros removidas); o job é idempotente e retomável.
- Negativas: uma consulta extra por requisição autenticada (status da conta no middleware); a linha de `user_accounts` e os conteúdos públicos permanecem (anônimos); a exportação grande pode estourar o limite do `Share` no Android (risco registrado na spec); a remoção real no Supabase só foi validada com um dublê até existir a `service_role` de desenvolvimento nos User Secrets.
- Impacto em código, operação e time: nova migration `AddAccountDeletion` (colunas de exclusão e `supabase_user_id` anulável), três rotas e `GET /auth/me` com `deletionScheduledFor`; nova configuração `Supabase:ServiceRoleKey` (segredo, só servidor); `AGENTS.md`, `ARCHITECTURE.md`, `QA.md`, `TESTING.md` e `DESIGN.md` descrevem o fluxo.
