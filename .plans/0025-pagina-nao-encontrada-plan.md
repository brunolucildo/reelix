# Plano — Página de endereço não encontrado

- **Status:** concluído (2026-11-29)
- **Slug:** 0025-pagina-nao-encontrada
- **Spec:** `.specs/0025-pagina-nao-encontrada.md`
- **Data:** 2026-11-29

## Contexto, objetivo e não-objetivos

Os da spec: trocar a página padrão do expo-router por uma tela própria com um caminho de volta. Fora: redirecionar sem tela, 404 no servidor web, sugestões.

## Decisões e premissas

- Rota `src/app/+not-found.tsx` (o expo-router a registra fora das guardas do `Stack.Protected`, então abre com e sem sessão; provado no E2E).
- Só primitivos existentes (`Screen`, `ScreenHeader` com `DocumentTitle`, `EmptyState` com a ilustração do kit); a ação usa `router.replace` para não deixar o endereço quebrado no histórico.
- Copy da spec §11. Sem dependência nova, sem ADR.

## Fatias

1. `e2e/tests/not-found.spec.ts` vermelho (3 testes) → tela → verde.
2. Manifesto (`nao-encontrada`, sem estados de dados), capturas `depois-375/768`, `design:audit`.
3. Docs e commit.

## Testes

E2E: sem sessão (título, axe, ação para a entrada), com sessão em `/nao-existe` e `/(tabs)` (ação para a Home). Jest não muda (tela sem lógica além da escolha da ação, coberta no E2E).

## Riscos e rollback

Nenhum risco de dados; rollback é remover a rota.
