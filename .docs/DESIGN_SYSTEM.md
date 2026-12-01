# Design System

> **Público:** quem cria ou altera componentes de UI do app mobile.
> **Obrigatório** em conjunto com `DESIGN.md`.
> **Estado:** atualizado em 2026-11-29 pela spec `0019` (design tokens e primitivos de UI). `mobile/src/theme/tokens.ts` é a fonte única de tokens, verificada por `npm run tokens:check`; os primitivos vivem em `mobile/src/components/ui/` e o lint bloqueia literais de design e componentes crus. A refatoração visual das telas é da spec `0020`.

## 1. Decisão

O design system do Reelix é **React Native `StyleSheet` + tokens em TypeScript**, dentro do app Expo (`mobile/`). `shadcn/ui` e `TailwindCSS` **não se aplicam** ao mobile: shadcn é para React web e o projeto não usa NativeWind. Só reconsidere shadcn/Tailwind se um dia existir um painel web separado.

| Item | Estado |
| --- | --- |
| Estilo | `StyleSheet.create`; sem NativeWind, styled-components nem biblioteca de UI |
| Tokens | `mobile/src/theme/tokens.ts`: `colors`, `spacing`, `typography`, `lineHeights`, `letterSpacings`, `textScale`, `radii`, `borderWidths`, `opacities`, `elevation`, `zIndices`, `motion`, `focusRing`, `dimensions`, `iconSizes`, `fontFamily` (objetos `as const`). `mobile/assets/brand/docs/design-tokens.json` é **gerado** deles (§3.3) |
| Verificação de tokens | `npm run tokens:check` (em `mobile/`): falha se o JSON divergir de `tokens.ts`, se `error` não tiver matiz própria ou se um par de contraste ficar abaixo da meta WCAG AA; imprime a tabela par → razão. `npm run tokens:sync` regenera o JSON. Script: `mobile/scripts/check-tokens.mjs` |
| Lint de design | `mobile/eslint.config.js`: `no-restricted-syntax` falha com hex, `fontWeight` e número diferente de 0/1 em `fontSize`, `lineHeight`, `letterSpacing`, raios, larguras de borda, `padding*`, `margin*`, `gap`, `width`/`height`/`min*`/`max*`, `opacity`, `zIndex`, `elevation`, sombra e `duration` (e em `width`/`height`/`transition`/`hitSlop` de JSX), fora de `src/theme`; `no-restricted-imports` falha com `Alert`, `TextInput`, `Switch` e `Animated` de `react-native` fora de `src/components/ui` |
| Fontes | Plus Jakarta Sans em 5 pesos (`@expo-google-fonts/plus-jakarta-sans`), carregada em `src/app/_layout.tsx` com `useFonts`; sem fallback |
| Tema | Só escuro e retrato (`userInterfaceStyle: "dark"`); sem tokens por tema (premissa P1 da `0019`) |
| Ícones e ilustrações | SVGs do kit `mobile/assets/brand/`, importados como componentes (`react-native-svg` + `react-native-svg-transformer`, `metro.config.js`); `Icon` registra os ícones de navegação em uso |
| Imagens | `expo-image` (`Image` com `contentFit="cover"`, `transition` = `motion.duration.fast`, 0 com reduzir movimento) |
| Componentes compartilhados | 19 arquivos em `components/ui` (§5.1) mais `index.ts`; navegação em `components/navigation`; composições por feature (§5.4); `ToastProvider` (§5.3) |
| Animação | `react-native-reanimated` (toast, drawer, `Skeleton`) com `motion` e o hook `useReducedMotion` (`src/lib/use-reduced-motion.ts`); `Animated` do RN proibido pelo lint |
| Compilador | `experiments.reactCompiler: true` e `typedRoutes: true` em `app.json` |
| Testes de UI | Nenhum arquivo de teste em `mobile/`; os primitivos aceitam `testID` (testes na `0022`/`0023`) |
| Alias de import | `@/` aponta para `mobile/src/` (`tsconfig.json`) |

Ao instalar ou mudar algo aqui, atualize esta tabela e `DESIGN.md` na mesma mudança.

## 2. Onde cada componente vive

| Tipo | Local hoje | Exemplo |
| --- | --- | --- |
| Tokens | `mobile/src/theme/tokens.ts` | `colors`, `spacing`, `motion` |
| Primitivo compartilhado | `mobile/src/components/ui/<nome>.tsx` (reexportado por `components/ui/index.ts`) | `button.tsx`, `input.tsx`, `text.tsx` |
| Hook de movimento | `mobile/src/lib/use-reduced-motion.ts` | `useReducedMotion`, `useMotionDuration` |
| Navegação compartilhada | `mobile/src/components/navigation/` | `tab-bar.tsx`, `screen-header.tsx`, `back-button.tsx` |
| Estados de bloco | `mobile/src/components/feedback/` | `section-state.tsx` |
| Componente de feature | `mobile/src/features/<modulo>/components/` | `auth/`, `catalog/`, `gamification/`, `home/`, `lists/`, `ratings/`, `social/`, `tracking/` |
| Provider com UI | `mobile/src/providers/` | `toast-provider.tsx` |
| Tela (rota) | `mobile/src/app/` (abas em `app/(tabs)/`) | `(tabs)/home.tsx`, `tracking.tsx` |
| Dados e API | `mobile/src/features/<modulo>/{api,hooks}/`, `mobile/src/lib/` | `http-client.ts`, `*-api.ts`, `use-tracking.ts` |
| Arte do kit de marca | `mobile/assets/brand/` | `navigation-icons/`, `badges/` |

Regras:

- Não ponha componente em `src/app/`: toda pasta e arquivo ali vira rota (Expo Router).
- Se o componente é usado em mais de uma tela ou feature e não depende de regra de negócio nem de chamada de API, ele é um **primitivo** e vive em `components/ui/`.
- Composição de feature (que conhece o domínio) fica em `features/<modulo>/components/` e acessa dados só por hooks de `features/<modulo>/hooks/`; `components/ui/` nunca importa de `features/`.
- Dentro de `components/ui/`, um primitivo importa outro pelo caminho do arquivo (`@/components/ui/text`), não pelo `index.ts`, para evitar ciclos.
- Arquivo em `kebab-case.tsx`; export nomeado em `PascalCase` (só as telas usam `export default`, por exigência do Expo Router).

## 3. Tokens

### 3.1 Estrutura

Tudo em `tokens.ts`, um valor por token (sem variantes por tema). Os nomes já são semânticos. Grupos cujo nome singular colide com a propriedade de estilo ficam no plural (`borderWidth: borderWidths.thin`).

| Grupo | Chaves |
| --- | --- |
| `colors` | `brand` `#FF3B30`, `brandSecondary` `#FF6B5E` (foco, links, destaque), `brandSurface` `#3B0F10`, `background` `#0F0F10`, `backgroundTransparent` `#0F0F1000`, `surface` `#1A1A1E`, `surfaceElevated` `#2A2A2E`, `border` `#2A2A2E` (separador decorativo), `borderStrong` `#707078` (borda de campo e controle), `textPrimary` `#FFFFFF`, `textSecondary` `#B8B8BD`, `onBrand` `#0F0F10` (texto sobre `brand`), `neutral` `#E5E7EB` (traço dos ícones do kit), `error` `#FF7AA8`, `success` `#9ADDAA`, `warning` `#FBBF24`, `info` `#38BDF8`, `white` `#FFFFFF`, `shadow` `#000000`, `overlayScrim` `#0F0F10B8` (72 %), `notificationLight` `#27D17F` (LED do canal Android) |
| `spacing` | `extraSmall` 4, `small` 8, `medium` 16, `large` 24, `extraLarge` 32 |
| `typography` | `display` 32, `title` 28, `section` 18, `body` 15, `bodySmall` 14, `caption` 12, `eyebrow` 11 |
| `lineHeights` | por papel de `typography`: `display` 40, `title` 36, `section` 24, `body` 22, `bodySmall` 20, `caption` 18, `eyebrow` 16 |
| `letterSpacings` | `tight` -0,8, `normal` 0, `wide` 1 |
| `textScale` | `maxFontSizeMultiplier` 1,5 (títulos e controles; corpo escala livre) |
| `radii` | `extraSmall` 4, `small` 8, `medium` 14, `large` 24, `pill` 999 |
| `borderWidths` | `thin` 1, `thick` 2 |
| `opacities` | `pressed` 0,75, `disabled` 0,55, `muted` 0,35 |
| `elevation` | `raised` e `overlay`: `shadowColor` (`colors.shadow`), `shadowOpacity`, `shadowRadius`, `shadowOffset` e `elevation` Android (4 e 12) |
| `zIndices` | `base` 0, `raised` 1, `overlay` 2, `toast` 1000 |
| `motion` | `duration`: `fast` 150, `base` 180, `exit` 200, `entrance` 220, `pulse` 900; `easing.standard` = cubic-bezier(0,42, 0, 0,58, 1) |
| `focusRing` | `color` = `brandSecondary`, `width` 2 |
| `dimensions` | alvos: `minimumTouchTarget` 44, `comfortableTouchTarget` 48; controles: `controlHeight` 54, `compactControlHeight` 44, `textAreaMinHeight` 104, `toggleRowMinHeight` 72, `statCardMinHeight` 92, `inlineActionMinWidth` 76; pôster: `posterWidth` 120, `posterHeight` 180, `rowPosterWidth` 64, `rowPosterHeight` 96, `thumbnailPosterWidth` 52, `thumbnailPosterHeight` 76; marca: `logoWidth` 120, `logoHeight` 36, `heroLogoMaxWidth` 280, `heroLogoHeight` 88, `attributionLogoWidth` 150, `attributionLogoHeight` 38, `headerSymbolSize` 28, `emptySymbolSize` 72, `splashLogoWidth` 220, `splashLogoHeight` 144 (`0033`); larguras: `drawerWidth` 320, `formMaxWidth` 440, `toastMaxWidth` 480, `contentMaxWidth` 620, `dialogMaxWidth` 640; outros: `avatarSize` 56, `badgeSize` 18, `checkboxSize` 22, `dotSize` 8, `accentBarWidth` 40, `accentBarHeight` 4, `progressBarHeight` 6, `indicatorWidth` 4, `iconSize` 24 |
| `iconSizes` | `small` 16, `medium` 24, `large` 32 |
| `fontFamily` | `regular` `PlusJakartaSans_400Regular`, `medium` `PlusJakartaSans_500Medium`, `semiBold` `PlusJakartaSans_600SemiBold`, `bold` `PlusJakartaSans_700Bold`, `extraBold` `PlusJakartaSans_800ExtraBold` |

Papel de cada cor e contraste em `DESIGN.md` §2; a tabela de contraste oficial é a saída de `npm run tokens:check`.

### 3.2 Regras

1. Hex só aparece em `tokens.ts` (lint). `design-tokens.json` nunca é importado pelo código nem editado à mão: mude `tokens.ts` e rode `npm run tokens:sync`.
2. `fontSize`, `lineHeight` e `letterSpacing` vêm de `typography`, `lineHeights` e `letterSpacings`; o peso é a família (`fontFamily`), nunca `fontWeight` (lint). Prefira o primitivo `Text`.
3. Espaçamento, raio, borda, opacidade, `zIndex`, sombra, duração e dimensão vêm dos grupos acima. O lint aceita só 0 e 1 literais (reset, `flex`, limites de animação).
4. Alvo de toque mínimo é `dimensions.minimumTouchTarget`. Medida nova que se repete ou é estrutural vira nome em `dimensions`; medidas próximas reusam o token existente (evite inflar a escala).
5. Texto sobre `brand` usa `onBrand` (5,41:1); branco dá 3,65:1.
6. `error` (`#FF7AA8`) é distinto de `brandSecondary` (25° de matiz) e de `brand` (23°); ainda assim, erro sempre vem com texto, não só cor.
7. Borda de campo e de controle usa `borderStrong` (3,53:1 sobre `surface`); `border` é só separador decorativo.
8. Foco visível usa `focusRing` (cor e largura).
9. Animação usa `motion` e consulta `useReducedMotion`/`useMotionDuration`; com reduzir movimento, entra e sai instantânea.
10. Cor nova entra em `tokens.ts`, passa no `tokens:check` (adicione o par em `contrastPairs` do script se for texto ou controle) e vai ao JSON pelo `tokens:sync`.

### 3.3 `tokens.ts` → `design-tokens.json`

O JSON do kit passou a ser gerado de `tokens.ts` e usa os nomes dele (premissa P6 da `0019`). Mapa dos nomes antigos do JSON:

| Antes (`design-tokens.json`) | Agora (nome de `tokens.ts`) |
| --- | --- |
| `colors.primary` | `colors.brand` |
| `colors.secondary` | `colors.brandSecondary` |
| `colors.surfaceRaised` | `colors.surfaceElevated` |
| `colors.text` | `colors.textPrimary` |
| `colors.textMuted` | `colors.textSecondary` |
| `colors.neutral` | `colors.neutral` (agora também em `tokens.ts`) |
| `radius.*` | `radii.*` (com `extraSmall` 4) |
| `spacing.xs`/`sm`/`md`/`lg`/`xl` | `spacing.extraSmall`/`small`/`medium`/`large`/`extraLarge` |
| `typography.family`/`fallback`/`titleWeight`/`bodyWeight` | `typography` (tamanhos) e `fontFamily` (famílias por peso); sem fallback, como o app |

O JSON tem ainda `brand: "Reelix"` e `generatedFrom` (aviso de que é gerado). `docs/palette.svg` não é verificado pelo script.

## 4. Contrato de componentes

Todo primitivo de `components/ui` deve (checklist para o PR):

- [ ] Usar **só tokens** (o lint bloqueia literais) e expor variantes explícitas (`variant`, `size`, `tone`, `appearance`) em vez de várias flags booleanas.
- [ ] Definir os estados aplicáveis: padrão, pressionado (`opacities.pressed`), foco visível (`focusRing`), desabilitado (`opacities.disabled`), carregando, erro, selecionado.
- [ ] Ser acessível: `accessibilityRole`, `accessibilityLabel` quando o rótulo visível não basta, `accessibilityState` (`disabled`, `busy`, `selected`, `checked`, `expanded`); alvo ≥ 44 px; nada de `autoFocus` por padrão.
- [ ] Aceitar `style` e `testID`.
- [ ] Não conter chamada de API, regra de negócio nem texto de produto fixo (rótulos genéricos como "Cancelar" e "Tentar novamente" são padrão sobrescrevível); texto e `accessibilityLabel` em pt-BR.
- [ ] Mostrar erro de API pelo toast (§5.3), nunca inline; validação de campo é inline.
- [ ] Não depender de `react-hook-form` (adaptadores ficam na feature, como o `AuthInput`).
- [ ] Animar com `reanimated` + `useReducedMotion`.
- [ ] Não precisar de `useMemo`/`useCallback` por padrão: o React Compiler está ligado.

Convenções: props tipadas em `type Props`; sem `any`; `children` para conteúdo composicional.

## 5. Componentes atuais

Contagens de uso: arquivos fora de `components/ui` que importam o componente (2026-11-29).

### 5.1 Primitivos (`components/ui/`)

| Componente | Arquivo (usos) | Props | Comportamento e acessibilidade |
| --- | --- | --- | --- |
| `Text` | `text.tsx` (3; base dos demais primitivos) | `variant` (`display`, `title`, `section`, `body` padrão, `bodySmall`, `caption`, `label`, `eyebrow`), `tone` (`primary`, `secondary`, `brand`, `accent`, `error`, `success`, `warning`, `onBrand`), `weight?` (família), `numeric?` (números tabulares), `header?`, `align?`, `style`, demais props de `Text` | Tamanho, `lineHeight` e família vêm de tokens; `header` dá `accessibilityRole="header"`; títulos, rótulos e `eyebrow` limitam a escala em `textScale.maxFontSizeMultiplier` (1,5). Para truncar, passe `numberOfLines` e dê `minWidth: 0` ao contêiner |
| `Icon` | `icon.tsx` (3) | `name` (22 ícones de `navigation-icons` em uso), `size` (`small`/`medium`/`large` de `iconSizes`), `tone` (`neutral`, `muted`), `rotate` (0/90/180/270), `accessibilityLabel?`, `style`, `testID` | Decorativo e oculto do leitor de tela por padrão; com `accessibilityLabel` vira `image`. `arrow-down` girado 90° é a seta de voltar/anterior (sem SVG novo). Os SVGs do kit têm traço fixo `neutral`, então `tone` só atenua |
| `Button` | `button.tsx` (52) | `label`, `onPress`, `variant` (`primary` padrão, `secondary`, `quiet`, `destructive`), `size` (`md` = `controlHeight`, `sm` = `compactControlHeight`), `loading?`, `disabled?`, `icon?`, `fullWidth?` (padrão `true`), `accessibilityLabel?`, `accessibilityHint?`, `style`, `testID`, `ref` | Substitui o `PrimaryButton` e o `SmallButton`. `primary`: `brand` com rótulo `onBrand`; `secondary`: `surfaceElevated` com borda `border`; `quiet`: transparente com rótulo `error`; `destructive`: `surfaceElevated` com borda e rótulo `error`. `loading` mostra spinner, mantém o rótulo como `accessibilityLabel`, marca `busy` e não dispara `onPress`. Foco: anel `focusRing` |
| `Input` | `input.tsx` (12) | `label` (visível), `value`, `onChangeText`, `hideLabel?`, `placeholder?`, `error?`, `hint?`, `multiline?`, `maxLength?` (contador "n/máx"), `inputMode?`, `keyboardType?`, `autoComplete?`, `autoCapitalize?`, `autoCorrect?`, `textContentType?`, `returnKeyType?`, `onSubmitEditing?`, `onBlur?`, `secureTextEntry?` (alternador Mostrar/Ocultar), `editable?`, `accessibilityHint?`, `style`, `testID` | Campo controlado sem `react-hook-form`; borda `borderStrong`, foco com `focusRing`, erro com borda `error` e mensagem abaixo (`accessibilityRole="alert"`). Nunca bloqueia colar nem usa `autoFocus`. `hideLabel` só para buscas com rótulo óbvio (o rótulo continua para o leitor de tela) |
| `Card` | `card.tsx` (1) | `variant` (`surface`, `elevated`, `form`), `padding` (`none`, `small`, `medium` padrão, `large`), `bordered?`, `onPress?` (vira `button`), `accessibilityLabel?`, `accessibilityHint?`, `style`, `testID` | Superfície com raio e padding por token; pressionável com foco visível |
| `Badge` | `badge.tsx` (2, com `SegmentedControl`) | `count`, `plus?`, `tone` (`brand`, `neutral`), `accessibilityLabel?`, `style`, `testID` | Some com `count <= 0`; mostra `99+` acima de 99. Oculto do leitor de tela por padrão: o controle decorado diz a contagem (ex.: "Notificações, 3 não lidas") |
| `Switch` | `switch.tsx` (3) | `label`, `description?`, `value`, `onValueChange`, `disabled?`, `accessibilityHint?`, `divided?` (padrão `true`), `style`, `testID` | Linha inteira é um elemento `switch` com `accessibilityState.checked` e `aria-checked` (web) e rótulo + descrição; no Android/iOS a trilha é o switch da plataforma, oculto do leitor; no web a linha desenha a trilha (`switchTrackWidth`/`Height`, `switchThumbSize`), porque o switch do RN Web é um `<input>` focável sem nome (spec `0024`). Substitui o `ToggleRow` (aparência única) |
| `Chip` | `chip.tsx` (1) | `label`, `selected`, `onPress`, `disabled?`, `style`, `testID` | Seleção múltipla (`checkbox`), 44 px, foco visível |
| `SegmentedControl` | `segmented-control.tsx` (10) | `options` (`value`, `label`, `icon?`, `accessibilityLabel?`, `badge?`), `value`, `onChange`, `kind` (`tabs` → `tablist`/`tab` com `selected`; `radio` → `radiogroup`/`radio` com `checked`), `appearance` (`pill`, `segment`, `underline`), `scrollable?`, `stretch?`, `accessibilityLabel?`, `style`, `testID` | Escolha única; seleção marcada por estado e forma, não só cor; alvo 44 px; rola na horizontal com `scrollable` e, nesse modo, mantém a opção selecionada inteira visível (rola ao trocar de valor, sem animação com "reduzir movimento"; spec `0033`). Substitui `TabButton`, `SegmentButton` e os `Pressable role="tab"` locais |
| `Pagination` | `pagination.tsx` (6) | `page`, `pageSize`, `totalCount`, `onChange`, `variant` (`pages`, `count`), `label?`, `unit?`, `isFetching?`, `style`, `testID` | Setas com `Icon` (anterior/próxima, rótulos pt-BR "Página anterior de X"), desabilitadas nas pontas e durante a busca; "Página X de Y" ou "Página X, N unidade" com números tabulares e live region. Substitui o `Pager` e as setas de `my-ratings` |
| `Skeleton` | `skeleton.tsx` (via `SectionState` e direto em 8 arquivos) | `width?`, `height`, `radius?`, `style`, `testID` | Bloco `surfaceElevated` com pulso de opacidade (`motion.duration.pulse`); estático com reduzir movimento; decorativo |
| `LoadingState` | `loading-state.tsx` (layout raiz, callback, registro de acompanhamento e coleções) | `label`, `variant` (`inline`, `fullscreen`), `hideLabel?`, `style`, `testID` | `inline`: spinner `brand` + texto. `fullscreen`: `logo-vertical` no tamanho do splash, com pulso (parado com reduzir movimento), e o texto abaixo sem deslocar o logo; `progressbar` com nome e `busy` (`0033`). Os dois com `accessibilityLiveRegion="polite"` |
| `BrandMark` | `brand-mark.tsx` (abas, carregamento, erros de tela cheia, vazios de tela, rodapé do Perfil) | `variant` (`symbol` 72, `symbolSmall` 28 em `symbol-red`, `vertical` do splash, `white` 120×36), `label?`, `style`, `testID` | Peça do kit em tamanho de token; sem `label` é decorativa (escondida do leitor de tela), com `label` é `image` com nome (`0033`) |
| `EmptyState` | `empty-state.tsx` (2) | `title`, `description?`, `action?` (`label`, `onPress`), `brand?` (símbolo da marca acima do texto, só nos vazios de tela; `0033`), `align?`, `style`, `testID` | Título, convite e ação opcional (`Button` secundário) |
| `ErrorState` | `error-state.tsx` (7) | `message`, `onRetry`, `retryLabel?` ("Tentar novamente"), `retrying?`, `style`, `testID` | Mensagem com `accessibilityRole="alert"` e botão de nova tentativa; o erro de API em si continua no toast. Substitui o `RetryState` |
| `Screen` | `screen.tsx` (2) | `edges?` (todas), `scroll` (`scroll`, `none`), `contentMaxWidth?`, `centered?`, `gap?`, `refreshControl?`, `style`, `contentStyle?`, `testID` | `SafeAreaView` + fundo `background` + gutter `spacing.medium` + `keyboardShouldPersistTaps="handled"`; listas longas usam `scroll="none"` com `FlatList` como filho. Usado por toda rota (direto ou via `AuthScreen`), conferido por `design:audit` |
| `ModalDialog` | `modal-dialog.tsx` (5) | `visible`, `title`, `onClose`, `busy?`, `children` | `Modal` sobre `overlayScrim` translúcido, diálogo `surface` com `elevation.overlay` e `dialogMaxWidth`; fade desligado com reduzir movimento. Fecha por botão (`Icon close`), toque no fundo ou voltar do Android, exceto em `busy`. Renderiza o próprio `ToastViewport` |
| `ConfirmDialog` | `confirm-dialog.tsx` (sair da conta, amizade, listas, histórico, avaliações, comentários, sair sem salvar) | `visible`, `title`, `description`, `confirmLabel` (nomeia a ação), `cancelLabel?`, `destructive?`, `onConfirm`, `onCancel`, `busy?` | Único padrão de confirmação (o alerta nativo não funciona no RN Web). Foco inicial no cancelar; `destructive` usa o `Button destructive`; `busy` bloqueia o fechamento |
| `IconAction` | `icon-action.tsx` (6) | `label`, `onPress`, `children` (o ícone), `selected?`, `disabled?`, `loading?`, `radio?` | Botão 44×44 com borda `thick`; papel `button`/`checkbox`/`radio`, com `aria-checked` quando há `selected` (o RN Web não traduz `accessibilityState.checked`); tooltip com o `label` em hover, foco e toque longo |
| `UserAvatar` | `user-avatar.tsx` | `name`, `avatarKey?`, `uri?`, `size?` | SVG do `avatarOptions`, depois imagem, depois inicial; `accessibilityRole="image"`. Substitui o antigo `SocialAvatar` |
| `Poster` | `poster.tsx` (`0020`) | `uri?`, `title`, `size` (`carousel`, `row`, `thumbnail`, `still`), `decorative?`, `style`, `testID` | Proporção fixa por tamanho (não desloca o layout); sem imagem, escreve o título sobre `surface`. `decorative` o esconde do leitor quando a linha já lê o título. Único lugar com `expo-image` para pôsteres |
| `Backdrop` | `backdrop.tsx` (`0020`) | `uri` | Imagem em sangria total atrás do cabeçalho do título; sempre oculta do leitor de tela |
| `FilmStripProgress` | `film-strip-progress.tsx` (`0020`) | `watched`, `total`, `label`, `showCount?` (padrão `true`), `style`, `testID` | O elemento memorável: episódios vistos como quadros de película (até `filmStripMaxFrames`, depois proporcional), "8 de 10" escrito ao lado; `progressbar` com `accessibilityValue`. Só para episódios |
| `ProgressBar` | `progress-bar.tsx` (`0020`) | `value` (0 a 1), `label`, `style`, `testID` | Barra fina `brand` sobre `brandSurface` para o que não é episódio (conquistas, etapas do onboarding); `progressbar` com porcentagem |
| `RatingStars` | `rating-stars.tsx` (`0020`) | `value`, `label`, `onChange?`, `size` (`small`, `medium`), `disabled?`, `testID` | Estrelas SVG com meia estrela; sem `onChange` é leitura (`image` com "4,5 de 5 estrelas"), com `onChange` é `adjustable`/botões de 44 px. `describeRating` gera o texto. Substitui os glifos `★◐☆` |
| `SectionHeader` | `section-header.tsx` (`0020`) | `title`, `action?` (`label`, `onPress`, `accessibilityLabel?`), `testID` | Título de seção (`header`) com link opcional "Ver tudo"; nada acima do título |
| `ListRow` | `list-row.tsx` (`0020`) | `label`, `detail?`, `onPress`, `role` (`link` padrão, `button`), `testID` | Linha de 44 px com linha fina embaixo, valor à direita ("3 de 5") e seta do kit; lê "rótulo, valor" |
| `Carousel` | `carousel.tsx` (`0020`) | `data`, `keyExtractor`, `renderItem`, `accessibilityLabel`, `onEndReached?`, `footer?`, `testID` | `FlatList` horizontal com gutter e espaço por token; usado pelas seções da Home |

### 5.2 Navegação

| Componente | Arquivo | Props | Comportamento |
| --- | --- | --- | --- |
| `TabBar` | `components/navigation/tab-bar.tsx` (layout de `app/(tabs)`) | `BottomTabBarProps` do `expo-router/tabs` | Cinco abas (Início, Buscar, Minha Lista, Amigos, Perfil); ativa com ícone, rótulo `semiBold` e fundo `brandSurface`, `accessibilityState.selected`; alvo ≥ 44 px; respeita a área segura inferior. Barra em JS, não `NativeTabs` (ADR `0019`) |
| `ScreenHeader` | `components/navigation/screen-header.tsx` | `title`, `subtitle?`, `back?` (`true` ou função), `actions?`, `brand?` | Título `title` à esquerda (`header`), com o `symbol-red` decorativo ao lado quando `brand` (só nas cinco abas; `0033`), `BackButton` acima quando a tela é empilhada, ações à direita; no web também dá nome à aba do navegador (`DocumentTitle`: `<title>` = `<title> \| Reelix`, spec `0024`) |
| `HeaderActions` | `components/navigation/screen-header.tsx` | `avatar?` | Sino com `Badge` de não lidas ("Notificações, N não lidas") e, com `avatar`, o avatar que abre a aba Perfil |
| `BackButton` | `components/navigation/back-button.tsx` | `onPress?` | Um `IconAction` "Voltar" (`Icon arrow-down` girado 90°); sem histórico, volta para a Home. O atalho "Ir para Home" saiu: as abas cumprem esse papel |

`AppHeader` e `UserDrawer` foram removidos pela `0020`; seus destinos estão em `DESIGN.md` §6.

### 5.2.1 Estados de bloco

| Componente | Arquivo | Props | Comportamento |
| --- | --- | --- | --- |
| `SectionState` | `components/feedback/section-state.tsx` | `loading`, `error?` (`message`, `onRetry`, `retrying?`), `empty?` (`title`, `description?`, `action?`, `brand?`), `skeleton` (`carousel`, `rows`, `stills`, `block`), `loadingLabel`, `children` | Mostra o `Skeleton` com a forma do conteúdo, o `ErrorState`, o `EmptyState` ou o conteúdo; um bloco que falha não derruba a tela. O toast de erro continua no hook |

### 5.3 Toast (`providers/toast-provider.tsx`)

| API | Contrato |
| --- | --- |
| `ToastProvider` | Envolve o app em `_layout.tsx`, dentro do `QueryClientProvider` e fora do `AuthProvider`; renderiza um único `ToastViewport` |
| `useToast()` | `{ toast, showToast(message, tone?), showError(message), dismissToast() }`; lança erro fora do provider. `tone` é `'error'` (padrão) ou `'success'` |
| `useErrorToast(error, message)` | Chama `showError(message)` quando `error` é verdadeiro (401 é tratado globalmente) |
| `ToastViewport` | Exibe o toast atual; renderizado **dentro** de todo `Modal` próprio (`ModalDialog`, `ConfirmDialog`) |

Comportamento: um toast por vez, some após 5 s, entra com fade `reanimated` de `motion.duration.base` (180 ms; instantâneo com reduzir movimento), no topo respeitando a área segura, `zIndices.toast` e `elevation.overlay`. Erro: borda, indicador e título "Algo deu errado" em `error`, live region `assertive`. Sucesso: `success`, "Tudo certo", `polite`. Fechar: botão de 44 px com `Icon close` e label "Fechar aviso".

### 5.4 Composições de feature (não são primitivos)

| Componente | Arquivo | Props | Papel |
| --- | --- | --- | --- |
| `TitlePosterCard` | `features/catalog/components/title-poster-card.tsx` | `title`, `detail?`, `children?`, `actionLabel?` | Item de carrossel: `Poster` + título + uma linha de detalhe; abre `/title/...` (`link`) |
| `MediaTitleRow` | `features/catalog/components/media-title-row.tsx` | `title` (`CatalogTitle`), `children?`, `layout?` (`'row'` ou `'poster'`) | Linha com `Poster`, tipo e ano (`describeTitle`: "Filme, 2024") e gêneros; `children` ficam abaixo (estrelas, ações). Usada na busca, listas e minhas avaliações |
| `AchievementMedal` | `features/gamification/components/achievement-medal.tsx` | `code`, `title`, `earned`, `size?` (64) | Mapeia 8 códigos para os SVGs de `badges/`; código desconhecido reserva o espaço; bloqueada com `opacities.muted`; `accessibilityRole="image"` |
| `AchievementCard` | `features/gamification/components/achievement-card.tsx` | `achievement` | Linha da tela Conquistas: medalha, nome, critério, estado por extenso (`describeAchievement`: "Bloqueada, 2 de 3") e `ProgressBar` enquanto bloqueada |
| `SocialActivityCard` | `features/social/components/social-activity-card.tsx` | `activity`, `compact?` | Atividade de amigo com `Poster`; busca o título por React Query, erro via toast |
| `NotificationRow` | `features/notifications/components/notification-inbox.tsx` | `item`, `onRead` | Linha de aviso; não lida diz "Nova" no texto além do ponto. `groupNotificationsByDay` agrupa por dia local ("Hoje", "Ontem", data) |
| `ReferenceList` | `features/lists/components/reference-list.tsx` | `references`, `details`, `collectionName`, `onRemove`, `renderExtra?` | Itens de Quero assistir, favoritos e listas como `MediaTitleRow`, com remoção confirmada por `ConfirmDialog` |
| `TrackedSeriesListSection` | `features/tracking/components/tracked-series-list-section.tsx` | `page`, `onPageChange` | Segmento Acompanhando da Minha Lista: séries com `FilmStripProgress` |
| `TitleCollectionActions` | `features/lists/components/title-collection-actions.tsx` | `title` | Ações Quero assistir, favoritar e adicionar a lista (com `ModalDialog`) |
| `RatingReviewSection` | `features/ratings/components/rating-review-section.tsx` | `targetId`, `targetType`, `seriesId?`, `allowRating?` (`true`) | Nota em meia estrela, comentário (`Input` multilinha com contador), audiência e spoiler; confirma exclusão com `ConfirmDialog destructive` |
| Seções da Home | `features/home/components/` | `DiscoveryFeedSection` (`title`, `type`, `category`, `genreIds?`), `FavoriteTitleSection`, `StartWatchingSection` ("Comece por aqui"), `TrackedSeriesSection` ("Continuar assistindo", com `FilmStripProgress`), `UpcomingCalendarSection` ("Próximos episódios": cartões de still com "Hoje"/"Amanhã"/"Em N dias", spec `0033`) | Todas sobre `SectionHeader` + `SectionState` + `Carousel` |
| `AuthInput<TValues>` | `features/auth/components/auth-input.tsx` (4 formulários) | `control`, `name`, `label`, `placeholder?`, `autoComplete?`, `autoCapitalize?`, `keyboardType?`, `textContentType?`, `secureTextEntry?`, `returnKeyType?` | Adaptador `Controller` do `react-hook-form` sobre `Input`; não fixa mais `textContentType` nem `autoCapitalize` (os formulários passam) |
| `AuthScreen` | `features/auth/components/auth-screen.tsx` | `title`, `subtitle`, `children` | `Screen` com `formMaxWidth`, logo branco, título `display` e formulário alinhados à esquerda, sem cartão |
| `ProfileHub` | `features/profile/components/profile-hub.tsx` | nenhuma | Aba Perfil: identidade, "Editar perfil", linhas para Conquistas, Minhas avaliações e Configurações, créditos do TMDB e "Sair da conta" com `ConfirmDialog` |

### 5.5 Lacunas que continuam

Entregue pela `0019`: `Text`, `Screen`, `Card`, `Input`, `SegmentedControl`, `Badge`, `Icon`, `Switch`, `Skeleton`, `EmptyState`, `ErrorState`, `LoadingState`, `Pagination`, `ConfirmDialog`. Entregue pela `0020`: adoção em todas as telas, `Poster`, `Backdrop`, `FilmStripProgress`, `ProgressBar`, `RatingStars`, `SectionHeader`, `ListRow`, `Carousel`, `SectionState`, `TabBar`, `ScreenHeader`. O que ainda falta:

| Ausente | O que existe no lugar | Quem resolve |
| --- | --- | --- |
| Ícone com cor por tom | SVGs do kit têm traço fixo; `Icon tone` só atenua | Kit com `currentColor` (fora da `0019`, P5) |
| `Card` em uso amplo | A `0020` trocou caixas por linhas finas; `Card` fica para objetos tocáveis isolados | Sob demanda |
| Testes de componente e `testID` em uso | Primitivos aceitam `testID`; não há runner | `0022`/`0023` |
| Leitura com TalkBack/VoiceOver registrada | Capturas web e `design:audit` | `0023` (manual até lá) |

## 6. Como adicionar um componente

1. Confirme em §5 e em `mobile/src/components/` que não existe equivalente; se o caso estiver em §5.5, é um candidato legítimo a primitivo.
2. Defina o contrato: propósito, props, variantes, estados e acessibilidade (§4). Escreva em pt-BR os rótulos e `accessibilityLabel`.
3. Crie o arquivo (primitivo em `components/ui/<nome>.tsx`, composição em `components/<dominio>/`) com `StyleSheet.create` e **só** tokens de `@/theme/tokens`. Precisa de um valor que não existe? Adicione o token primeiro.
4. Use ícones e ilustrações do kit (`mobile/assets/brand/`) importados como SVG; não use glifos de texto nem outra biblioteca de ícones.
5. Trate os estados: carregando, desabilitado, erro e foco. Erros de API passam pelo toast, não pelo componente.
6. Verifique alvo de 44px, roles, labels, `accessibilityState` e contraste dos pares novos (use os números de `DESIGN.md` §2.5 ou calcule).
7. Use o componente em pelo menos uma tela real e, se a tela mudou, atualize `.docs/design/wireframes/reelix-visual-wireframes.html`.
8. Rode `npm run lint`, `npx tsc --noEmit` e, se mexeu em token, `npm run tokens:check` em `mobile/` antes de concluir.
9. Atualize este documento (§1, §5 e §5.5) se o contrato ou o local mudar.

## 7. Do / Don't

| Faça | Não faça |
| --- | --- |
| Compor primitivos para montar uma tela | Copiar um componente e trocar uma cor |
| Usar `colors.brand` e demais tokens | Escrever `#FF3B30` no componente |
| Manter um único `Button` com `variant`/`size` | Criar `RedButton`, `BigButton` |
| Passar `loading`/`disabled` ao botão | Esconder o botão enquanto envia |
| Importar `@/theme/tokens` | Importar valores de `design-tokens.json` no código |
| Testar estados e leitor de tela | Validar só o caminho feliz |
| Registrar a nova lacuna em §5.5 ou `DESIGN.md` §13 | Deixar dívida sem documentar |

## 8. Lacunas para implementar

Resolvidas pela `0019` (2026-11-29):

- [x] `Text` com variantes de `typography` e `lineHeights`.
- [x] `Screen` (área segura, rolagem, gutter); `Card`; `Input` genérico controlado (o `AuthInput` virou adaptador).
- [x] `SegmentedControl` (unifica `TabButton`, `SegmentButton` e os `Pressable role="tab"`), `Badge` e `Icon`.
- [x] `EmptyState`, `ErrorState` e `Skeleton`; o `EmptyState` usava `ui/empty-state.svg` até a `0033`, que trocou a ilustração pelo símbolo da marca (`brand`).
- [x] `Button` com `style`, `size`, `icon` e `destructive` (substitui `PrimaryButton` e `SmallButton`).
- [x] `←` e `×` trocados por `Icon` (`arrow-down` girado e `close`).
- [x] Tokens de sombra, elevação, `lineHeight`, `letterSpacing`, borda, opacidade, duração, `zIndex`, foco e dimensões; zero hex, `fontSize`, padding, raio e dimensão literais fora de `theme` (lint).
- [x] `tokens.ts` e `design-tokens.json` sincronizados por script; `error` distinto de `brandSecondary`.
- [x] Animações em `react-native-reanimated` com reduzir movimento.
- [x] `expo-symbols`, `@expo/ui` e `expo-glass-effect` removidos; PNGs do template e `assets/expo.icon/` removidos.

Ainda abertas (ver §5.5):

- [x] Adoção dos primitivos em todas as telas, `ProgressBar`, `RatingStars`, `SectionHeader`, `ListRow`, `Poster`, `FilmStripProgress` e confirmações no `ConfirmDialog` (`0020`).
- [ ] Testes de componente com `testID` (`0022`/`0023`).
