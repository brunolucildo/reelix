# 0024 — Correções no web: login e acessibilidade achados pelo E2E

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** concluída (2026-11-29)
- **Slug:** correcoes-web-login-e-acessibilidade
- **Data:** 2026-11-29
- **Atualizado em:** 2026-11-29
- **Owner:** Tech lead (a confirmar)
- **Relacionados:** spec `0023` e ADR 0022 (suíte E2E que achou os defeitos); `.docs/QA.md` §6, dívidas 18, 19 e 20; `e2e/support/axe-exceptions.ts`; `e2e/tests/sign-in.spec.ts` (`test.fail`); ADR 0016 (primitivos) e ADR 0019 (abas e `Stack.Protected`)

## 1. Escopo

### Dentro do escopo

- Entrar pela tela de entrada (`/`) no web leva à Home (`/home`), não a "Unmatched Route" em `/(tabs)` (dívida 18).
- Checkbox e switch expõem o estado marcado no web (`aria-checked`), não só pelo rótulo (dívida 19): `IconAction` com `selected` e o primitivo `Switch`.
- Zerar as violações serious e critical do axe nas 10 telas da `0023` (dívida 20):
  - `document-title`: cada rota define o título do documento no web;
  - `aria-required-attr`, `label`, `nested-interactive`: checkbox e switch com um único elemento interativo, com nome e estado;
  - `label-content-name-mismatch`: o nome acessível contém o texto visível ("Marcar como assistido" no detalhe, "Conquistas" no hub Perfil);
  - `aria-prohibited-attr`: o esqueleto de carregamento (`SectionState`) não põe `aria-label` numa `View` sem papel.
- Esvaziar `e2e/support/axe-exceptions.ts`, tirar o `test.fail` do login, passar a verificar `aria-checked` nos testes de coleções e rodar o axe também no estado de carregamento da Início.
- Atualizar `QA.md` (dívidas 18 a 20 resolvidas), `TESTING.md` §7.4 e, se o comportamento dos primitivos mudar, `DESIGN_SYSTEM.md`.

### Fora do escopo

- Violações `moderate` e `minor` do axe e telas fora das 10 da `0023` (entrada, cadastro, onboarding, episódio, avaliações, perfil de amigo, editar perfil); ficam para uma spec de acessibilidade ampla.
- Verificação com TalkBack ou VoiceOver no nativo (dívida 9; continua manual, mas o nativo não pode piorar, R8).
- Mudar visual, copy de fluxo, rotas públicas ou deep links.
- Suporte do web como plataforma de produto (premissa Q6 da `0020`/`0023`: o web é ambiente de teste).

## 2. Contexto

A suíte E2E da `0023` roda o app no build web de produção e achou três defeitos que a spec não podia corrigir (ela proibia mudar o app para o teste passar):

1. Depois de `signInWithPassword` na tela `/`, o `Stack.Protected` do `src/app/_layout.tsx` troca de grupo e o expo-router navega para `/(tabs)`, que nenhuma rota atende. A sessão fica salva e abrir `/home` funciona. Não verificado no nativo.
2. `IconAction` (`components/ui/icon-action.tsx`) e `Switch` (`components/ui/switch.tsx`) passam o estado por `accessibilityState.checked`, que o React Native Web 0.21 não traduz para `aria-checked`; o `Switch` ainda renderiza a linha com papel `switch` e, dentro dela, o `<input>` do switch nativo do RN Web, focável e sem rótulo.
3. O axe acusa, além disso, falta de `<title>` em todas as rotas, nomes acessíveis que não contêm o texto visível e `aria-label` em `View` sem papel no esqueleto de carregamento.

Hoje essas violações ficam numa lista nomeada (`e2e/support/axe-exceptions.ts`) e o teste de login de sucesso está marcado como falha esperada. Corrigir agora fecha o épico de testes com a suíte sem exceções e evita que usuários do web caiam numa página de erro ao entrar.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Quem usa o app no web (hoje: o time, nos testes e capturas) e quem usa leitor de tela no web |
| Decisão ou ação que muda | O CI passa a reprovar qualquer violação serious/critical nas 10 telas, sem lista de exceções, e o login pela tela é provado de ponta a ponta |
| Resultado esperado       | Login no web abre a Home; checkbox e switch anunciam o estado; 0 violações serious/critical nas 10 telas |
| Métrica de sucesso       | Linha de base: 19 exceções do axe (10 telas sem título, 3 sem `aria-checked`, 2 `label`, 2 `nested-interactive`, 2 `label-content-name-mismatch`) e 1 `test.fail`. Meta: 0 exceções, 0 `test.fail`, suíte E2E verde em 20 execuções seguidas |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Entrar pela tela `/` (e pela troca de sessão em geral) leva à Home, no web e no nativo; sair continua levando à entrada | Must | Given o formulário de entrada no web, When o login é aceito, Then a URL é `/home` e a Home aparece; o teste de login de `sign-in.spec.ts` passa sem `test.fail`; Given o app nativo, When entra, Then abre a Home (verificação manual em `QA.md` §5.5) |
| R2  | Rotas e deep links não mudam (`/home`, `/search`, `/lists`, `/social`, `/profile`, `reelix://auth/callback`, links de notificação); uma sessão salva encontrada ao abrir `/` também leva à Home | Must | Given os testes E2E e Jest existentes, When rodam, Then passam sem mudar URLs; Given uma sessão salva, When abre `/`, Then está em `/home` |
| R3  | Checkbox (`IconAction` com `selected`) expõe `role="checkbox"` e `aria-checked` coerente com o estado no web | Must | Given o detalhe de um título, When favorita, Then `getByRole('checkbox', { name: ..., checked: true })` acha o controle; o teste de coleções verifica `checked`, não só o rótulo |
| R4  | `Switch` vira um único controle acessível no web: um elemento com `role="switch"`, nome (rótulo e descrição) e `aria-checked`, sem outro elemento focável dentro | Must | Given Notificações e Conquistas, When o axe roda, Then não há `aria-required-attr`, `label` nem `nested-interactive`; `getByRole('switch', { name, checked })` funciona; Tab foca o switch uma vez só |
| R5  | Toda rota define o título do documento no web, no formato `<Título da tela> \| Reelix` (premissa) | Must | Given cada uma das 10 telas, When abre, Then `document.title` é o esperado e o axe não acusa `document-title` |
| R6  | O nome acessível de botões e links contém o texto visível (WCAG 2.5.3) | Must | Given o detalhe e o hub Perfil, When o axe roda, Then não há `label-content-name-mismatch`; ex.: "Marcar como assistido: Farol de Areia" e "Conquistas, 0 de 5" com o texto visível no início |
| R7  | O esqueleto de carregamento anuncia o carregamento com um papel válido (ex.: `progressbar` ou `status`), sem `aria-label` em `View` sem papel | Must | Given a Início carregando (rota da API segurada pelo teste), When o axe roda, Then 0 violações serious/critical; o teste do axe passa a cobrir esse estado |
| R8  | O nativo não piora: estados de checkbox e switch continuam anunciados pelo `accessibilityState`; os testes Jest dos primitivos passam | Must | Given `npm run test:coverage`, Then verde com o piso atual; Given os testes de `Button`, `Switch` e `IconAction`, Then verificam o estado acessível |
| R9  | `e2e/support/axe-exceptions.ts` fica vazio (a estrutura continua, para exceções futuras com dono) | Must | Given a suíte, When roda, Then 0 exceções e 0 violações serious/critical nas 10 telas |
| R10 | Documentação: dívidas 18, 19 e 20 do `QA.md` resolvidas; `TESTING.md` §7.4 sem a seção de achados pendentes; `DESIGN_SYSTEM.md` descreve o contrato acessível de `Switch` e `IconAction` | Must | Given os docs, When `grep -n "test.fail" .docs` roda, Then não cita teste marcado como falha |

## 5. Fluxos e estados

- **Caminho feliz:** usuário sem sessão abre `/`, preenche e-mail e senha, toca "Entrar" e cai na Home em `/home`; no detalhe, marca favorito e o leitor de tela anuncia "marcado"; em Notificações, alterna um switch e ouve o novo estado.
- **Vazio:** não se aplica a esta spec (as telas mantêm os estados vazios da `0020`).
- **Carregando:** o esqueleto da Início anuncia "Carregando ..." com papel válido (R7); o botão "Entrar" mantém o estado de carregamento atual.
- **Erro:** credencial recusada continua na entrada com o toast atual (`sign-in.spec.ts`); erro de rede na Home continua com toast e "Tentar novamente" (`errors.spec.ts`).
- **Sucesso parcial:** não se aplica.
- **Cancelamento/retry:** sair da conta continua voltando à entrada e apagando a sessão (`profile.spec.ts`).

## 6. Acceptance Criteria

- [ ] Given o web, When entra pela tela de entrada, Then está em `/home` com a Home visível, sem `test.fail` no teste.
- [ ] Given o nativo (APK de development), When entra e sai, Then abre a Home e volta à entrada (registro em `QA.md` §1.3 ou na evidência da spec).
- [ ] Given uma sessão salva, When abre `/`, Then está em `/home`.
- [ ] Given favorito, Quero assistir e os switches de Notificações e Conquistas, When o estado muda, Then `aria-checked` acompanha.
- [ ] Given as 10 telas e a Início carregando, When o axe roda, Then 0 violações serious/critical e `axe-exceptions.ts` vazio.
- [ ] Given `npm run test:e2e`, `npm run test:coverage`, `npm run lint`, `npx tsc --noEmit`, `npm run design:audit`, Then todos passam.
- [ ] Given 20 execuções seguidas da suíte E2E, Then 0 falhas.

## 7. O que fazer

1. Reproduzir cada achado com o teste que já existe (`sign-in.spec.ts` sem `test.fail`, axe sem exceções) e ver falhar.
2. Corrigir a navegação pós-login sem mudar rotas (por exemplo, rota inicial ou âncora do grupo `(tabs)`, ou redirecionamento explícito), decidindo pela opção que também vale no nativo.
3. Corrigir `IconAction` e `Switch` no primitivo (não em cada tela), com testes Jest do estado acessível.
4. Definir o título de documento por rota e ajustar os rótulos de R6 e o esqueleto de R7.
5. Esvaziar a lista do axe, cobrir o estado de carregamento da Início e medir a estabilidade.
6. Atualizar `QA.md`, `TESTING.md`, `DESIGN_SYSTEM.md` e as capturas da `0020` que mudarem (`design:audit`).

## 8. O que não fazer

- Não esconder violação com `aria-hidden`, `role="presentation"` em controle interativo, `disableRules` do axe ou nova entrada na lista de exceções.
- Não usar `testID` onde há nome acessível; não trocar seletor por papel por seletor de CSS nos testes.
- Não mudar rotas públicas, deep links nem `app.json` além do necessário para R1 (se precisar, justificar no plano).
- Não mexer em `Platform.OS === 'web'` por tela; correção de web fica no primitivo ou no layout.
- Não alterar a API nem o banco.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Dependência | Suíte E2E e axe da `0023`; primitivos da `0019` | Usar os testes existentes como prova de falha antes de corrigir |
| Risco       | A correção de navegação muda o comportamento do nativo (rota inicial, voltar do Android) | Teste manual no APK de development; teste Jest do `_layout` se viável |
| Risco       | `aria-checked` via props `aria-*` do RN Web diverge do `accessibilityState` no nativo | Passar os dois a partir do mesmo valor no primitivo; testes Jest para o nativo e E2E para o web |
| Risco       | Trocar o switch nativo do RN Web por um controle próprio muda o visual | Manter o visual dos tokens; recapturar Notificações e Conquistas |
| Risco       | Título do documento por rota duplica texto do `ScreenHeader` | Derivar do mesmo título da tela, num ponto só |

## 10. Resultado

Como validar que a spec foi atendida:

- **Comando/verificação:** em `e2e/`, `npm run test:e2e` e `npx playwright test --repeat-each=20`; em `mobile/`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run design:audit`; `grep -n "test.fail" e2e/tests` e o conteúdo de `e2e/support/axe-exceptions.ts`.
- **Evidência esperada:** suíte E2E verde sem `test.fail`; `AXE_EXCEPTIONS` vazio; 20 execuções sem falha; Jest verde; registro manual do login no nativo.
- **Comportamento observável:** no web, entrar leva à Home; leitor de tela anuncia o estado de favoritos e switches; a aba do navegador mostra o nome da tela.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Premissa (2026-11-29, na implementação): URL desconhecida digitada (inclusive `/(tabs)`) continua mostrando a página padrão "Unmatched Route"; uma tela `+not-found` própria é decisão de produto e entra no manifesto e nas capturas da `0020`, fora desta spec. O caminho que levava a `/(tabs)` (login) foi corrigido | R2 | Não | Usuário |
| Premissa: formato do título do documento `<Título da tela> \| Reelix` (o `design:audit` proíbe ponto médio) | R5 | Não | Usuário |
| O login no nativo também cai numa rota inexistente? (não verificado na `0023`) | R1 (gravidade e teste manual) | Não | Tech lead, no teste do APK |
| Premissa: escopo do axe limitado às 10 telas da `0023` e a serious/critical; demais telas e níveis ficam para outra spec | Tamanho | Não | Usuário |
| Premissa: o rótulo de "Marcar como assistido" passa a começar pelo texto visível (ex.: "Marcar como assistido: Farol de Areia"); os testes E2E e Jest que usam o rótulo antigo mudam junto | R6 | Não | Tech lead |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-29 | Criação da spec a partir das dívidas 18 a 20 do `QA.md` | Achados da suíte E2E da `0023`; pedido do usuário após o merge do PR #17 |
| 2026-11-29 | Implementada: E2E 24/24 e 480/480 em 20 execuções, sem `test.fail` nem exceções do axe; Jest 96. Pendente: login no APK nativo (verificação manual) | Plano `.plans/0024-correcoes-web-login-e-acessibilidade-plan.md` |
| 2026-11-29 | Confirmada pelo usuário; R2 troca "`/(tabs)` digitado não mostra Unmatched Route" por "sessão salva em `/` vai para a Home" | `/(tabs)` só era alcançado pelo bug do login; tratar URL desconhecida exige uma rota `+not-found` (decisão de produto) |
