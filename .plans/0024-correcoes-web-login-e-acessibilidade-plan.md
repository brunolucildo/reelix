# Plano — Correções no web: login e acessibilidade

- **Status:** concluído (2026-11-29)
- **Slug:** 0024-correcoes-web-login-e-acessibilidade
- **Spec:** `.specs/0024-correcoes-web-login-e-acessibilidade.md`
- **Data:** 2026-11-29

## Contexto

A suíte E2E da `0023` (PR #17, mesclado) deixou três dívidas no `QA.md` (18 a 20): login no web caindo em `/(tabs)`, checkbox e switch sem `aria-checked` e 19 exceções do axe numa lista nomeada, além de um `test.fail` no login.

## Objetivo

R1 a R10 da spec: login leva à Home, estados de seleção expostos no web, 0 violações serious/critical nas 10 telas (também com a Início carregando), lista de exceções vazia, sem `test.fail`.

## Não-objetivos

Tela `+not-found` própria; violações `moderate`/`minor`; telas fora das 10; TalkBack/VoiceOver; mudança visual.

## Usuários e permissões

Sem mudança.

## Fluxos e estados

Os da spec §5.

## Requisitos

R1 a R10 da spec (R2 ajustado na implementação; ver Decisões).

## Contratos de dados

Nenhum.

## Integrações

Nenhuma.

## Decisões e premissas

- **Login (R1, R2):** quando o grupo protegido troca, o `StackRouter` do expo-router cria a rota `(tabs)` sem estado filho (`ROUTE_NAMES_CHANGED`, fallback para a primeira rota) e o web publica a URL `/(tabs)`. `unstable_settings.initialRouteName` no grupo de abas não resolveu (testado). Decisão: hook `useHomeAfterSignIn` no `RootNavigator`, que, na transição sem sessão → com sessão, troca por `/home` só se a rota atual for de entrada (`/`, `/sign-up`, `/forgot-password`). Não toca no `auth/callback` (recuperação de senha) nem em deep links, e cobre a sessão salva ao abrir `/`.
- **R2 ajustado:** `/(tabs)` digitado continua mostrando a página padrão; tratar URL desconhecida exige uma rota `+not-found` (manifesto e capturas da `0020`), decisão de produto fora desta spec.
- **Estado de seleção (R3, R4):** `aria-checked` ao lado do `accessibilityState` (mesma origem) em `IconAction`, `Chip`, `Switch`, `SegmentedControl` (rádio), `SpoilerToggle`, `TitleResult`, `AvatarPicker` e a escolha de lista. No nativo o React Native converte `aria-checked` em `accessibilityState`, então o Jest prova o estado nativo e o E2E o atributo do web.
- **Switch no web (R4):** o switch do RN Web é um `<input>` focável sem nome dentro da linha; no web a linha desenha a trilha com tokens novos (`switchTrackWidth` 40, `switchTrackHeight` 24, `switchThumbSize` 18). No Android/iOS nada muda.
- **Título (R5):** `DocumentTitle` (`expo-router/head`) em `ScreenHeader`, `TitleHeader` e no cabeçalho do perfil de amigo: `<Tela> | Reelix`.
- **Nome acessível (R6):** "Marcar como assistido: <título>" e "Assistido: <título>. Toque para desmarcar"; `ListRow` no web deixa o nome vir do texto visível.
- **Carregamento (R7):** placeholders de carregamento com papel `progressbar` (`SectionState` e os 8 placeholders de tela).
- Sem ADR: sem dependência nova, sem contrato novo; padrões ficam no `DESIGN_SYSTEM.md`.

## Abordagem (fatias)

1. Login: teste sem `test.fail` (vermelho), hook + Jest, E2E verde, teste de sessão salva em `/`.
2. Seleção: Jest dos primitivos, `aria-checked`, trilha web do `Switch`, `switches.spec.ts`, coleções com `checked`.
3. Axe: título, nomes, placeholders, exceções vazias, axe com a Início carregando.
4. Gates, estabilidade, docs, commit.

## Arquivos previstos

`mobile/src/app/_layout.tsx`, `mobile/src/features/auth/hooks/use-home-after-sign-in*.ts`, `mobile/src/components/{ui,navigation,feedback}/*`, telas com placeholders e rádios, `mobile/src/theme/tokens.ts` e `design-tokens.json`, `mobile/src/test-utils/router-mock.tsx`, `e2e/tests/*`, `e2e/support/axe-exceptions.ts`, `.docs/{QA,TESTING,DESIGN_SYSTEM}.md`.

## Testes

Jest: `use-home-after-sign-in.test.ts` (5), `toggles.test.tsx` (3), `tracking.test.tsx` com os nomes novos. E2E: `sign-in.spec.ts` (3), `switches.spec.ts` (1), `collections.spec.ts` com `checked`, `accessibility.spec.ts` (10 telas com título + Início carregando).

## Riscos e rollback

Navegação no nativo não verificada no APK nesta execução (o hook só age nas rotas de entrada). Rollback: reverter o commit.

## Critério de pronto

Suíte E2E verde sem `test.fail` nem exceções, 20 execuções seguidas sem falha, gates do mobile verdes, docs atualizados, commit e push.

## Perguntas abertas

As da spec §11.
