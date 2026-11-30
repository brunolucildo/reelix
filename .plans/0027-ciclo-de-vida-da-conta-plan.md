# Plano — Ciclo de vida da conta: exportar e excluir

- **Status:** concluído (2026-11-30)
- **Slug:** 0027-ciclo-de-vida-da-conta
- **Spec:** `.specs/0027-ciclo-de-vida-da-conta-exportar-e-excluir.md`
- **Data:** 2026-11-30

## Contexto, objetivo e não-objetivos

Os da spec (REELIX-008): exportar os dados em JSON e excluir a conta com 14 dias para desistir, senha e anonimização. Fora: exportação por e-mail/CSV, backups, login por link mágico.

## Decisões e premissas

Registradas no ADR 0024. Ajustes feitos na implementação, depois de ler o código:

- A audiência do modelo é só `Private`/`Public`: privados apagados, públicos anônimos como "Usuário Reelix" (nome anônimo já usado), sem rótulo novo "Usuário removido".
- `SupabaseUserId` anulável (migration `AddAccountDeletion`); a lápide corta o vínculo.
- Esconder a conta desativada passa por um ponto só (`IUserProfileDirectory` omite contas desativadas) mais filtros nas listas de amigos/pedidos e no ranking, em vez de mexer em cada caso de uso.
- Um 401 `recent_login_required` não encerra a sessão no app (`isUnauthorizedError` o exclui); um 403 `account_pending_deletion` reabre a leitura da conta.
- `expo install` não alcançou o proxy aqui; não houve dependência nova no app (a exportação nativa usa o `Share` do React Native).

## Fatias

1. Domínio e migration; portas (`IAccountDataContributor`, `IInactiveAccountDirectory`, `IIdentityAccountRemover`, `IAccountErasureTransaction`).
2. Casos de uso, endpoints, middleware de conta desativada, limites (3 exportações por hora).
3. Contribuidores dos 7 módulos, adaptador do Supabase, job de exclusão, dublê no host de E2E.
4. Mobile: erro com `code`, hooks e telas (Conta e dados, diálogo com senha, conta em exclusão), gate no root.
5. E2E, manifesto e capturas, wireframe, docs, ADR.

## Testes

xUnit: domínio (10), casos de uso e job com fakes (18), remoção no Supabase, mapeamento de erros, limites, worker; integração com PostgreSQL (6: exportar, senha recente, bloqueio, esconder, cancelar, excluir de vez com anonimização). Jest: erros, cliente de consulta e telas de conta. E2E: exportar, senha errada e certa, conta agendada some para os outros.

## Riscos e rollback

Exclusão definitiva é irreversível: 14 dias, senha recente e teste de integração com dados em todos os módulos. A migration tem `Down`. Rollback do código: reverter o commit (as contas já apagadas não voltam).
