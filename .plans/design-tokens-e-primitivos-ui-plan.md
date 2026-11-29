# Plano — Design tokens e primitivos de UI

- **Status:** concluído (ver relatório da execução)
- **Slug:** design-tokens-e-primitivos-ui
- **Spec:** `.specs/0019-design-tokens-e-primitivos-ui.md`
- **Data:** 2026-11-29

## Contexto

Depois da `0018`, `mobile/src/components/ui/` já tem dez primitivos herdados (`PrimaryButton`, `IconAction`, `ModalDialog`, `ConfirmDialog`, `UserAvatar`, `ToggleRow`, `Chip`/`SegmentButton`/`TabButton`, `SmallButton`, `Pager`, `LoadingState`/`RetryState`), os dois `Alert.alert` já viraram `ConfirmDialog` e o `Switch` cru só existe dentro do `ToggleRow`. Faltam a camada de tokens (erro distinto, `lineHeight`, borda, opacidade, sombra, `zIndex`, movimento, foco), os primitivos básicos (`Text`, `Screen`, `Card`, `Input`, `Icon`, `Badge`, `Skeleton`, `EmptyState`, `ErrorState`) e regras de lint que impeçam a volta dos literais.

Linha de base refeita em 2026-11-29 (pós-`0018`, mesmos greps de §10 da spec, em `mobile/`):

| Medida | Spec (pré-0018) | Agora |
| --- | --- | --- |
| Hex fora de `theme` | 2 | 2 |
| `fontSize` literal | 1 | 1 |
| `lineHeight` literal | 18 | 21 |
| `letterSpacing` literal | 5 | 5 |
| padding/margin numéricos | 14 | 14 |
| `borderRadius` literal | 2 | 2 |
| dimensões literais ≥ 2 | 85 (+2 JSX) | 77 (+2 JSX) |
| `borderWidth` / `opacity` / `zIndex` / sombra | 40 / 17 / 9 / 5 | 56 / 21 / 9 / 5 |
| Durações literais | 5 | 5 |
| `Alert.alert` | 2 | 1 (comentário no `confirm-dialog.tsx`; a `0018` já trocou os dois usos) |
| `<TextInput` fora de `ui` | 15 | 11 |
| `<Switch` fora de `ui` | 3 | 0 (`ToggleRow` da `0018`) |
| `primary-button` | 21 arquivos | 47 arquivos |
| Glifos `←` `×` | 4 | 4 |
| `role="tab"` fora de `ui` | 10 | 9 |
| `useNativeDriver`/`Animated.` | — | 9 |
| Arquivos em `components/ui` | 0 | 10 |

## Objetivo

Fundação visual única: tokens completos e verificados por script (sincronia com o JSON do kit + contraste WCAG), primitivos com contrato de acessibilidade, movimento via `reanimated` com "reduzir movimento", lint que bloqueia literais de design e componentes crus, sem redesenhar telas.

## Não-objetivos

Redesenho de telas, navegação, copy, skeleton por tela, virtualização (`0020`); testes de componente (`0022`/`0023`); tema claro, tablet, web como alvo; `ProgressBar`, `RatingStars`, `SectionHeader`, `Divider`.

## Usuários e permissões

Não se aplica (nenhum dado, endpoint ou permissão muda).

## Fluxos e estados

Os da spec §5: primitivos de vazio/carregando/erro; erro de API continua no toast; `ConfirmDialog` cancela por botão, fundo ou voltar (bloqueado em `busy`); com reduzir movimento, toast, drawer e `Skeleton` ficam estáticos.

## Requisitos

R1–R19 da spec, sem alteração.

## Contratos de dados

`mobile/assets/brand/docs/design-tokens.json` passa a ser gerado por `npm run tokens:sync` a partir de `tokens.ts` (nomes de `tokens.ts`). Ninguém no código o importa.

## Integrações

Nenhuma.

## Decisões e premissas

- Decisão: grupos novos em plural quando o nome singular colide com a propriedade de estilo (`lineHeights`, `letterSpacings`, `borderWidths`, `opacities`, `elevation`, `zIndices`, `motion`, `focusRing`), para que `borderWidth: borderWidths.thin` não sombreie variáveis locais.
- Decisão: `tokens:check` lê `tokens.ts` com o próprio TypeScript instalado (`ts.transpileModule`), sem dependência nova.
- Decisão: as regras de literal valem em todo `src` exceto `src/theme`; as regras de import cru (`Alert`, `TextInput`, `Switch`, `Animated`) valem fora de `src/components/ui`.
- Decisão: `Pager` vira `Pagination` (mesmas variantes) com `Icon`; `TabButton`/`SegmentButton` viram `SegmentedControl`/`Tab`; `PrimaryButton` vira `Button`.
- Premissas P1–P7 da spec.
- Premissa: medidas próximas foram unificadas num único token (ex.: 52 → `controlHeight` 54; 560 → `contentMaxWidth` 620; 42×62 → miniatura 52×76) para evitar inflação de tokens (risco da §9).

## Abordagem

1. Tokens + `scripts/check-tokens.mjs` (`tokens:sync`, `tokens:check`).
2. Primitivos em `components/ui/` + `index.ts`.
3. `useReducedMotion` + toast e drawer em `reanimated`.
4. Migração de `PrimaryButton`, `AuthInput`, `TextInput`, abas, `Pager`, glifos e literais.
5. Regras de lint.
6. Limpeza de assets/dependências.
7. Docs e gates.

## Arquivos previstos

- `mobile/src/theme/tokens.ts`, `mobile/scripts/check-tokens.mjs`, `mobile/package.json`, `mobile/eslint.config.js`
- `mobile/src/components/ui/*`, `mobile/src/hooks/use-reduced-motion.ts`
- Telas e componentes de feature tocados pela adoção mínima
- `.docs/DESIGN_SYSTEM.md`, `.docs/DESIGN.md`, `mobile/assets/brand/README.md`

## Testes

- Unitário/integração/E2E: não existem no mobile (`0022`/`0023`).
- Automático: `npm run lint`, `npx tsc --noEmit`, `npm run tokens:check`, `npm audit --audit-level=high`, `npx expo-doctor`, `npx expo config`, `npx expo export --platform web`.
- Manual: Expo web exportado em 375 px (Entrada, telas públicas) com Playwright; sem dispositivo nem API no container.

## Riscos e rollback

- Risco: migração de animação quebrar drawer/toast no dispositivo; regra de lint com falso positivo.
- Como reverter: reverter o commit da branch; nenhum dado nem contrato muda.

## Critério de pronto

- [x] Gates mobile e `tokens:check` passam; greps de §10 a zero (exceto `<Switch`, ver P8 da spec).
- [x] `DESIGN_SYSTEM.md` e `DESIGN.md` atualizados.
- [ ] Roteiro manual em dispositivo (fora do alcance do container; ver relatório).

## Perguntas abertas

Nenhuma bloqueante; ver premissas.
