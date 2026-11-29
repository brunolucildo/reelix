# 0025 — Página de endereço não encontrado

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** concluída (2026-11-29)
- **Slug:** pagina-nao-encontrada
- **Data:** 2026-11-29
- **Atualizado em:** 2026-11-29
- **Owner:** Usuário (decisão de 2026-11-29: "tela com ação")
- **Relacionados:** spec `0024` (premissa de R2: URL desconhecida fora do escopo); ADR 0019 (abas e `Stack.Protected`); `.docs/DESIGN.md`; manifesto de telas da `0020` (`mobile/scripts/screens/screens.mjs`)

## 1. Escopo

### Dentro do escopo

- Uma rota `+not-found` do expo-router com a tela "Página não encontrada" no padrão do app (`Screen`, `ScreenHeader`, `EmptyState`), em pt-BR.
- Uma ação: "Ir para o Início" com sessão (vai para `/home`) ou "Ir para a entrada" sem sessão (vai para `/`).
- Vale para qualquer endereço sem rota, inclusive `/(tabs)` digitado, no web e em deep link no nativo.
- Manifesto de telas, capturas e `design:audit`; teste E2E; docs.

### Fora do escopo

- Redirecionar sem mostrar a tela (opção descartada pelo usuário).
- Código HTTP 404 no servidor do Expo web (o app é servido estático no E2E; produção web não existe).
- Sugestões de busca ou de títulos na página.

## 2. Contexto

Hoje um endereço inexistente mostra a página padrão do expo-router ("Unmatched Route", em inglês, com link para o sitemap). A `0024` corrigiu o caminho que levava a `/(tabs)`, mas deixou a página padrão para qualquer URL digitada ou deep link quebrado.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Quem abre um link quebrado (deep link antigo, URL digitada, notificação com rota que mudou) |
| Decisão ou ação que muda | Em vez de uma página técnica em inglês, a pessoa entende o que houve e volta ao app com um toque |
| Resultado esperado       | Tela em pt-BR com um caminho de volta |
| Métrica de sucesso       | 0 ocorrências de "Unmatched Route" e de link para `_sitemap` nos testes E2E |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Endereço sem rota mostra a tela "Página não encontrada", com título de documento "Página não encontrada \| Reelix" | Must | Given `/nao-existe` ou `/(tabs)`, When abre, Then aparece o cabeçalho "Página não encontrada" e não aparece "Unmatched Route" nem link para `_sitemap` |
| R2  | Com sessão, a ação "Ir para o Início" abre `/home`; sem sessão, "Ir para a entrada" abre `/` | Must | Given cada estado de sessão, When toca na ação, Then está na rota esperada |
| R3  | A tela não exige sessão e não revela nada da conta | Must | Given sem sessão, Then a tela abre e não mostra dados da conta nem chama a API |
| R4  | Acessível: um cabeçalho, botão com nome, 0 violações serious/critical do axe | Must | Given a tela, When o axe roda, Then 0 serious/critical |
| R5  | Entra no manifesto de telas, com capturas `depois-375/768` e motivo para não ter estados de dados | Must | `npm run design:audit` passa |

## 5. Fluxos e estados

- **Caminho feliz:** abre um link quebrado, vê a tela e toca na ação.
- **Vazio / carregando / erro de dados:** não se aplica (a tela não busca dados).
- **Erro:** não se aplica.
- **Sucesso parcial:** não se aplica.
- **Cancelamento/retry:** "Voltar" do sistema funciona como em qualquer tela.

## 6. Acceptance Criteria

- [ ] Given `/nao-existe` sem sessão, Then aparece "Página não encontrada" e "Ir para a entrada" leva à tela de entrada.
- [ ] Given `/nao-existe` e `/(tabs)` com sessão, Then "Ir para o Início" leva à Home.
- [ ] Given a tela, Then o axe não acusa serious/critical e o título do documento é "Página não encontrada | Reelix".
- [ ] Given `npm run design:audit`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage` e `npm run test:e2e`, Then passam.

## 7. O que fazer

1. Teste E2E primeiro (vermelho com a página padrão).
2. `src/app/+not-found.tsx` com os primitivos; a ação depende da sessão.
3. Manifesto, capturas, docs (`DESIGN.md` se listar telas, `QA.md`).

## 8. O que não fazer

- Não redirecionar automaticamente; não usar texto em inglês; não criar dados falsos na tela.
- Não alterar rotas existentes nem o `app.json`.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Risco       | `+not-found` e o `Stack.Protected` interagirem (rota escondida por guarda) | Teste E2E com e sem sessão |
| Dependência | Primitivos da `0019`/`0020` | Reuso, sem componente novo |

## 10. Resultado

- **Comando/verificação:** `npm run test:e2e` (novo `not-found.spec.ts` + axe), `npm run design:audit`.
- **Evidência esperada:** testes verdes; capturas em `.docs/design/captures/nao-encontrada/`.
- **Comportamento observável:** link quebrado mostra a tela em pt-BR com um botão de volta.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Premissa: copy "Página não encontrada" / "Este endereço não existe no Reelix." / "O link pode estar incompleto ou ter mudado." | Texto | Não | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-29 | Criação | Pedido do usuário após a `0024`; opção "tela com ação" |
| 2026-11-29 | Implementada: `src/app/+not-found.tsx`, `e2e/tests/not-found.spec.ts` (3), manifesto e capturas; E2E 27/27, Jest 96, lint, tipos e `design:audit` verdes | Plano `.plans/0025-pagina-nao-encontrada-plan.md` |
