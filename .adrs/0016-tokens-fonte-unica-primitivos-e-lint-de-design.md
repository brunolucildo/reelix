# 0016 — Tokens como fonte única verificada, primitivos de UI e lint de design no mobile

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0019` (`.specs/0019-design-tokens-e-primitivos-ui.md`); complementa o ADR 0015 (primitivos em `components/ui`) e o ADR 0002
- **Nota de numeração:** número definitivo atribuído pelo orquestrador na integração (era provisório `XXXX`).

## Contexto

Depois da `0018`, o mobile tinha tokens parciais (sem `lineHeight`, borda, opacidade, sombra, `zIndex`, duração ou foco), `error` com o mesmo hex de `brandSecondary`, borda de campo com 1,38:1, ~80 dimensões e 56 larguras de borda literais, duas fontes de tokens com nomes diferentes (`tokens.ts` e `design-tokens.json`), animações com `Animated` (`useNativeDriver: false`) sem "reduzir movimento" e nenhum `Text`, `Input`, `Card`, `Screen` ou estado vazio/erro compartilhado. A `0020` vai refazer as telas e precisa de blocos de construção estáveis e de uma forma de impedir que literais voltem. Não há testes mobile (`0022`), então a proteção tem de vir de ferramentas que já rodam no gate.

## Decisão

1. **`mobile/src/theme/tokens.ts` é a fonte única.** Ganha `lineHeights`, `letterSpacings`, `textScale`, `borderWidths`, `opacities`, `elevation`, `zIndices`, `motion`, `focusRing`, `iconSizes`, mais cores (`error` `#FF7A59`, `borderStrong`, `onBrand`, `neutral`, `shadow`, `overlayScrim`, `notificationLight`) e dimensões nomeadas. `assets/brand/docs/design-tokens.json` é **gerado** dele com os mesmos nomes.
2. **Verificação por script sem dependência nova:** `mobile/scripts/check-tokens.mjs` lê `tokens.ts` com o TypeScript já instalado; `npm run tokens:sync` regenera o JSON e `npm run tokens:check` falha se o JSON divergir, se `error` não tiver matiz própria (≥ 20° de `brand` e `brandSecondary`) ou se um par de contraste declarado ficar abaixo de WCAG AA (texto 4,5:1, componente 3:1).
3. **Lint de design no `eslint.config.js`:** `no-restricted-syntax` proíbe hex, `fontWeight` e números diferentes de 0/1 em propriedades de design fora de `src/theme`; `no-restricted-imports` proíbe `Alert`, `TextInput`, `Switch` e `Animated` de `react-native` fora de `src/components/ui`.
4. **Primitivos com contrato** em `src/components/ui` (`Text`, `Icon`, `Button`, `Input`, `Card`, `Badge`, `Switch`, `Chip`, `SegmentedControl`, `Pagination`, `Skeleton`, `LoadingState`, `EmptyState`, `ErrorState`, `Screen`, `ModalDialog`, `ConfirmDialog`, `IconAction`, `UserAvatar`): só tokens, `style` e `testID`, acessibilidade embutida, foco visível. `PrimaryButton`, `SmallButton`, `Pager`, `ToggleRow`, `TabButton`/`SegmentButton` e `RetryState` foram absorvidos e removidos.
5. **Movimento com `react-native-reanimated`** (já instalado) e um hook único `useReducedMotion` (`src/lib/use-reduced-motion.ts`); toast, drawer, diálogo, imagens e `Skeleton` ficam estáticos com reduzir movimento.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Style Dictionary (ou similar) gerando `tokens.ts` a partir do JSON | Padrão de mercado, multiplataforma | Dependência nova; o JSON não é consumido por ninguém; inverteria a fonte que o app já usa | Custo sem benefício enquanto só existe o app RN |
| Plugin ESLint próprio ou `eslint-plugin-react-native` (`no-inline-styles`, `no-color-literals`) | Regras prontas | Dependência nova; não cobre `lineHeight`, dimensões, `opacity` nem imports crus | `no-restricted-syntax` com seletores cobre o caso sem pacote |
| Biblioteca de UI (Tamagui, Gluestack, React Native Paper) | Componentes prontos | Troca de stack, outra identidade visual, peso no bundle | Contraria o ADR 0002 e a decisão de `StyleSheet` + tokens (`DESIGN_SYSTEM.md` §1) |
| Manter `Animated` do RN com `useNativeDriver: true` | Sem migração | Não cobre `translateX` com largura dinâmica de forma uniforme; reanimated já está instalado e exigido por peers | Usar a dependência existente e remover a ambiguidade |

## Consequências

- Positivas: uma fonte de tokens verificável no gate; erro e destaque distinguíveis; borda de campo e foco com contraste de componente; telas novas compõem primitivos acessíveis; literais e componentes crus não voltam sem quebrar o lint.
- Negativas: medidas próximas foram unificadas (pequenas mudanças visuais, por exemplo 52 → 54 px, 42×62 → 52×76); o `Switch` unificado perdeu as três aparências antigas; regras de lint por seletor podem precisar de exceções novas quando surgir uma propriedade de design não listada.
- Impacto em código, operação e time: `npm run tokens:check` entra nos gates do mobile (`QA.md` §3); quem muda um token roda `tokens:sync`; a `0020` adota os primitivos nas telas e a `0022` os testa.
