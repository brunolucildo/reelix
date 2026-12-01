# Design

> **Público:** qualquer pessoa que crie, altere ou revise UI do app mobile.
> **Obrigatório** para tarefas de interface. Complementa `DESIGN_SYSTEM.md`.
> **Estado:** baseline auditado em 2026-11-19, atualizado em 2026-11-29 pela spec `0019` (tokens, primitivos, movimento) e pela `0020` (navegação por abas, as 19 telas refeitas, tira de película, estados por bloco). Descreve a UI **como está** (tema escuro único, Sora). Plano visual: `.plans/design-refatoracao-visual-das-telas-plan.md`; capturas antes/depois em `.docs/design/captures/`.

## 1. Direção

Interface **cinematográfica**: superfícies quase pretas, tipografia branca de alto contraste e um acento vermelho-alaranjado de marca. Use o vermelho para ação primária, navegação ativa e ênfase; não o use como preenchimento de tela inteira nem como gradiente decorativo. Os demais tons de apoio (verde, âmbar, azul) existem só para estados.

Fontes da identidade, em ordem de autoridade:

1. `mobile/src/theme/tokens.ts`: o que o app realmente usa.
2. `mobile/assets/brand/` (logos, ícones, badges, avatares): kit de marca editável. `docs/design-tokens.json` é **gerado** de `tokens.ts` (`npm run tokens:sync`).
3. `.docs/design/visual_identity.png`: **mood board**, não especificação. Ele mostra valores e tipografia diferentes do kit (ver §13.2); em conflito, vale o kit e o `tokens.ts`.
4. `.docs/design/wireframes/reelix-visual-wireframes.html`: wireframes AS IS / TO BE (ver §11).

Princípios, em ordem de prioridade:

1. **Legibilidade** vence estilo. Texto branco ou `textSecondary` sobre superfícies escuras; nunca texto de corpo em cor de acento.
2. **Dados reais.** Nada de título, contagem ou módulo simulado: se o módulo não existe, omita a UI ou mostre um estado vazio explícito.
3. **Feedback claro.** Erro de API em toast; validação e sucesso inline; todo estado (carregando, vazio, erro) é desenhado.
4. **Consistência por tokens.** Cor, espaçamento, tipografia e raio vêm de `tokens.ts`, não de valores soltos.
5. **Acento com intenção.** Uma ação primária por tela em `brand`; destaques secundários em `brandSecondary`.
6. **Movimento contido.** Transições curtas e funcionais, nunca decorativas em excesso.
7. **Acessível por padrão.** Alvos de 44px, roles e labels, estados que não dependem só de cor.

Decisões da `0020` (detalhe no plano visual):

- **Superfície só para objetos.** O fundo é `background`; `surface` fica para pôsteres, campos, chips e diálogos. Blocos de tela se separam por espaço e por linha fina (`border`), nunca por caixa.
- **Um elemento memorável:** a **tira de película** (`FilmStripProgress`), que mostra episódios vistos de uma série ou temporada como quadros de filme, com "8 de 10" escrito ao lado. Ela só mede episódios; o resto usa `ProgressBar`.
- **Um movimento orquestrado:** a entrada do cabeçalho do título (fundo e título sobem com `motion.duration.entrance`), desligada com reduzir movimento.
- **Sem cromo de template:** nada de rótulo em caixa alta acima de título (eyebrow), meta strings unidas por `·`, `→` em botão ou gradiente decorativo. Títulos alinhados à esquerda.

## 2. Paleta

### 2.1 Tokens atuais (`colors`)

| Token | Hex | Papel no código |
| --- | --- | --- |
| `brand` | `#FF3B30` | Ação primária (`Button primary`), seleção, badge de não lidas, spinner, trilha de progresso |
| `brandSecondary` | `#FF6B5E` | Foco (`focusRing`), links, destaque e rótulos de ação; **não** é mais cor de erro |
| `brandSurface` | `#3B0F10` | Fundo de controle selecionado (`IconAction`, `Chip`, `SegmentedControl segment`) |
| `background` | `#0F0F10` | Fundo de tela |
| `backgroundTransparent` | `#0F0F1000` | Início do degradê do hero do título; borda transparente reservada ao foco |
| `surface` | `#1A1A1E` | Cartões, campos, drawer, diálogo |
| `surfaceElevated` | `#2A2A2E` | Botão secundário, botões de ícone, toast, placeholder de pôster, `Skeleton` |
| `border` | `#2A2A2E` | Separadores decorativos (mesmo hex de `surfaceElevated`) |
| `borderStrong` | `#707078` | Borda de campo e de controle (3,53:1 sobre `surface`, 4,02:1 sobre `background`) |
| `textPrimary` | `#FFFFFF` | Texto principal |
| `textSecondary` | `#B8B8BD` | Texto de apoio, metadados, placeholder de campo |
| `onBrand` | `#0F0F10` | Texto e spinner sobre `brand` |
| `neutral` | `#E5E7EB` | Traço dos ícones do kit (antes só no JSON) |
| `error` | `#FF7AA8` | Texto, borda e indicador de erro, rosa para não se confundir com o vermelho da marca (campo, toast, `Button quiet`/`destructive`) |
| `success` | `#9ADDAA` | Confirmação inline, toast de sucesso |
| `warning` | `#FBBF24` | Avisos inline: validação, limite de seleção, nota de privacidade |
| `info` | `#38BDF8` | Definido, sem uso em `mobile/src` |
| `white` | `#FFFFFF` | Thumb do `Switch`, alguns textos |
| `shadow` | `#000000` | Cor de `elevation.*` |
| `overlayScrim` | `#0F0F10B8` | Fundo translúcido do `ModalDialog` e do drawer |
| `notificationLight` | `#27D17F` | LED do canal de notificação Android (`push-registration.ts`) |

Hex só existe em `tokens.ts` (o lint bloqueia o resto). Fora de `src`, `app.json` repete `#0F0F10` (ícone adaptativo e splash).

### 2.2 Outras cores do kit de marca

Nenhuma: `neutral` entrou em `tokens.ts` e o `design-tokens.json` é gerado dele.

### 2.3 Regras de uso

- Texto sobre `brand` usa `onBrand` (contraste 5,41:1), nunca branco (3,65:1).
- Erro (`error`, rosa `#FF7AA8`) e destaque (`brandSecondary`) têm cores distintas (25° de matiz); mesmo assim, erro vem sempre com mensagem em texto e, no toast, com o título "Algo deu errado". Decisão por script (P2 da `0019`); Design aprova na revisão.
- Cor nunca é o único indicador de estado; combine com texto, ícone ou `accessibilityState` (ver §8 para os casos que hoje descumprem).
- Não crie cor nova no componente. Uma cor nova entra em `tokens.ts`, passa no `npm run tokens:check` e chega ao `design-tokens.json` pelo `npm run tokens:sync`.

### 2.4 Tema

Só **tema escuro**: `app.json` fixa `userInterfaceStyle: "dark"` e o código não usa `useColorScheme` nem `Appearance`. Não há tema claro nem tokens semânticos por tema; `colors` é um objeto único. Se um tema claro vier, será decisão de spec (ver §13).

### 2.5 Contraste calculado

`npm run tokens:check` (em `mobile/`) calcula WCAG 2.x para os pares abaixo e falha abaixo da meta (texto 4,5:1; componente 3:1). Valores de 2026-11-29; **nada foi medido em dispositivo**.

| Par | Contraste | Meta |
| --- | --- | --- |
| `textPrimary` sobre `background` / `surface` / `surfaceElevated` | 19,72 / 17,35 / 14,29 | 4,5 |
| `textSecondary` sobre `background` / `surface` / `surfaceElevated` | 9,98 / 8,78 / 7,24 | 4,5 |
| `onBrand` sobre `brand` | 5,41 | 4,5 |
| `error` sobre `background` / `surface` / `surfaceElevated` | 7,68 / 6,76 / 5,57 | 4,5 |
| `success` sobre `background` / `surface` | 12,48 / 10,99 | 4,5 |
| `warning` sobre `background` / `surface` | 11,81 / 10,39 | 4,5 |
| `info` sobre `background` / `surface` | 9,20 / 8,10 | 4,5 |
| `brandSecondary` sobre `brandSurface` | 5,95 | 4,5 |
| `borderStrong` sobre `surface` / `background` | 3,53 / 4,02 | 3 |
| `focusRing` (`brandSecondary`) sobre `surface` / `background` | 6,20 / 7,05 | 3 |
| `brand` sobre `background` | 5,41 | 3 |

Fora do script: `textPrimary` sobre `brand` dá 3,65 (não use para texto); `border` sobre `background`/`surface` dá 1,38/1,21 (só separador decorativo); texto com `opacity` de estado e texto sobre pôster/backdrop **não medidos**.

## 3. Tipografia

Família: **Plus Jakarta Sans** (`@expo-google-fonts/plus-jakarta-sans`, a fonte do modelo de marca; troca da Sora na spec `0026`), carregada uma vez no `app/_layout.tsx` com `useFonts` em cinco pesos, referenciados só por `fontFamily` de `tokens.ts`. Não há fallback configurado: se a fonte falha, o app mostra uma tela de erro (`accessibilityRole="alert"`) em vez de cair em fonte do sistema.

| Token `fontFamily` | Fonte | Usos |
| --- | --- | --- |
| `regular` | `PlusJakartaSans_400Regular` | Corpo, metadados |
| `medium` | `PlusJakartaSans_500Medium` | Itens de menu, rótulos secundários |
| `semiBold` | `PlusJakartaSans_600SemiBold` | Rótulos de campo, links, títulos de card |
| `bold` | `PlusJakartaSans_700Bold` | Botões, títulos de seção, nomes |
| `extraBold` | `PlusJakartaSans_800ExtraBold` | Título de tela de autenticação (`display`) |

| Token `typography` | Tamanho | Observação |
| --- | --- | --- |
| `display` | 32 | Título das telas de autenticação (1 uso) |
| `title` | 28 | Títulos de tela |
| `section` | 18 | Cabeçalho de seção e de diálogo |
| `body` | 15 | Texto corrido e rótulo de botão |
| `bodySmall` | 14 | Texto de apoio, rótulos de campo, links |
| `caption` | 12 | Metadados, erro de campo, legenda |
| `eyebrow` | 11 | Sobretítulo (2 telas: `notifications`, `onboarding`) |

Regras:

- `fontSize`, `lineHeight`, `letterSpacing` e `fontFamily` vêm sempre dos tokens (`typography`, `lineHeights`, `letterSpacings`, `fontFamily`); o lint bloqueia literais e `fontWeight`.
- `lineHeights` por papel: `display` 40, `title` 36, `section` 24, `body` 22, `bodySmall` 20, `caption` 18, `eyebrow` 16. `letterSpacings`: `tight` -0,8 (título `display`), `wide` 1 (`eyebrow`).
- Corpo mínimo do app é 15px e metadados chegam a 11px. Não há regra de tamanho mínimo documentada além disso.
- Escala dinâmica de fonte: o primitivo `Text` limita títulos, rótulos e `eyebrow` a `textScale.maxFontSizeMultiplier` (1,5); corpo escala livre (P3 da `0019`). **Não testado** com fonte grande do sistema em dispositivo.
- O primitivo `Text` (`components/ui/text.tsx`) aplica tamanho, `lineHeight` e família por `variant`; a adoção nas telas é gradual (`0020`).

## 4. Espaçamento, raios e dimensões

`spacing` (múltiplos de 4): `extraSmall` 4, `small` 8, `medium` 16, `large` 24, `extraLarge` 32.

`radii`: `extraSmall` 4, `small` 8 (campos, botões de ícone), `medium` 14 (botões, cartões, diálogos), `large` 24 (cartão de formulário), `pill` 999 (avatares, botões circulares).

`borderWidths` (`thin` 1, `thick` 2), `opacities` (`pressed` 0,75, `disabled` 0,55, `muted` 0,35), `elevation` (`raised`, `overlay`), `zIndices` (`base`, `raised`, `overlay`, `toast`), `focusRing` e `dimensions` (alvos, alturas de controle `controlHeight` 54 e `compactControlHeight` 44, pôsteres, logos, larguras máximas, badge, ícones) estão listados em `DESIGN_SYSTEM.md` §3.1.

Desde a `0019`, nenhum `padding`/`margin`, raio, borda, opacidade, `zIndex`, sombra, duração ou `width`/`height`/`min*`/`max*` literal existe fora de `src/theme` (o lint aceita só 0 e 1). Medidas próximas foram unificadas (por exemplo 52 → `controlHeight` 54, 560 → `contentMaxWidth` 620, miniatura 42×62 → 52×76).

Layout:

- Orientação **retrato** (`app.json`). Não há breakpoints, layout de tablet nem de paisagem; a largura é limitada por `maxWidth` de token (`formMaxWidth` 440 na autenticação, `dialogMaxWidth` 640 em diálogos, `contentMaxWidth` 620 em conteúdo).
- Área segura: o primitivo `Screen` (`SafeAreaView` com `edges`) é usado por `settings` e `AuthScreen` (entrada, cadastro, recuperação de senha e `tracking`); `home`, `lists`, `my-ratings` e `social-profile` usam `SafeAreaView` direto. As demais telas não tratam a área segura explicitamente (adoção do `Screen` na `0020`); **o efeito em dispositivo não foi verificado**.
- Alvos de toque de no mínimo 44×44px (`dimensions.minimumTouchTarget`, 79 usos).

## 5. Marca, ícones, ilustrações e badges

Fonte: `mobile/assets/brand/` (SVGs editáveis; PNGs gerados por `npm run brand:generate`). Veja o `README.md` da pasta para o catálogo completo.

- **Logos** (`logos/`): `logo-horizontal` (cor, em fundo escuro), `logo-white` (monocromático branco, cabeçalho), `logo-vertical` (splash), `logo-black` (fundo claro), `symbol` (marca isolada em gradiente, a partir de 48 px), `symbol-red` (silhueta `#FF3B30` abaixo de 48 px, spec `0033`) e `tmdb-logo-blue` (atribuição de dados, no hub da aba Perfil, `profile-hub.tsx`). Não redesenhe, recolora nem aproxime o logo com texto estilizado.
- **Ícones de app** (`app-icons/`): ícone escuro, alternativo vermelho, primeiro plano e monocromático do Android, favicon. O ícone da loja não serve de primeiro plano adaptativo.
- **Ícones de navegação** (`navigation-icons/`): 28 SVGs 24×24 com traços explícitos; os 22 em uso estão registrados no primitivo `Icon`; `calendar`, `filter`, `fire`, `pause`, `play` e `share` ficam como reserva do kit. A seta de voltar é `arrow-down` girado 90°. Preserve traço e preenchimento; não troque por emoji nem por glifo de plataforma.
- **Ícones de gênero** (`genre-icons/`, 9 SVGs 48×48): **nenhum import em `mobile/src`**.
- **Badges** (`badges/`, 8 medalhas 96×108): usados pelo `AchievementMedal`, um por código de conquista.
- **Avatares** (`avatars/`, 9 desenhos, `viewBox="0 0 100 100"`): `noir`, `cosmic`, `phantom`, `comedy`, `animation`, `adventure`, `robot`, `vampire`, `maestro` (nomes, temas e regras no `README.md` da pasta). A opção "iniciais" remove a chave persistida. Nova opção exige atualização coordenada do catálogo mobile (`avatarOptions` em `user-avatar.tsx`), do domínio e da restrição SQL; a API não aceita URL externa como chave. Não há upload de avatar.
- **Ilustrações de UI**: `ui/empty-state.svg` e `ui/splash-screen.svg` ficam como reserva editável, sem uso. O splash usa `logo-vertical.png` (via `app.json`) e os vazios de tela usam o símbolo (spec `0033`).

**Onde a marca aparece no app (spec `0033`).** Use sempre o primitivo `BrandMark` (`symbol`, `symbolSmall`, `vertical`, `white`), decorativo por padrão:

- **Abas:** `symbol-red` ao lado do título das cinco abas (`ScreenHeader brand`). As telas empilhadas não têm símbolo.
- **Carregamento de tela cheia:** `logo-vertical` no tamanho do splash (`splashLogoWidth` 220), com pulso. O splash nativo fica até a fonte carregar (`SplashScreen.preventAutoHideAsync` no `_layout`) e é trocado por esse carregamento sem mudar o logo de lugar.
- **Erros de tela cheia** (inicialização e fonte): o `symbol` fica acima do título.
- **Vazios de tela** (`EmptyState brand`, ou `brand: true` no `empty` do `SectionState`): o `symbol` aparece só quando o vazio ocupa a tela ou o segmento selecionado. São eles a página não encontrada, os links inválidos de título e de episódio, o perfil indisponível, Notificações, Buscar, Amigos, os segmentos da Minha Lista, Minhas avaliações e Pessoas bloqueadas. Vazios de seção (Início, comentários, lista selecionada, Conquistas, Acompanhamento) ficam só com texto.
- **Fim do hub Perfil:** `logo-white` e "Versão X.Y.Z", lida do `app.json`, lidos pelo leitor de tela como um só elemento ("Reelix, versão 1.0.0").

Uso dos SVGs: importados como componentes (`react-native-svg` + `react-native-svg-transformer`, configurado em `metro.config.js`), com `width`/`height` vindos de `dimensions.iconSize`, `logoWidth` etc. Atenção ao reaproveitamento de ícones: `clock.svg` serve a "Quero assistir" e a "Acompanhamento".

Os logos `logo-white` e `logo-horizontal` trazem o slogan "Your stories. Your screen." em inglês: é parte do asset de marca e foi mantido (não se edita o logo).

Os PNGs do template Expo (`assets/images/`) e `assets/expo.icon/` foram removidos pela `0019` (sem referência em `src`, `app.json`, `plugins`, `scripts`, `eas.json` ou `metro.config.js`).

## 6. Navegação e estrutura de tela

- **Cinco abas** (decisão Q4 da spec `0020`, opção B; `app/(tabs)/`, barra própria `components/navigation/tab-bar.tsx`, ADR `0019`): **Início** (`/home`), **Buscar** (`/search`), **Minha Lista** (`/lists`), **Amigos** (`/social`) e **Perfil** (`/profile`). O grupo `(tabs)` não entra na URL; rotas públicas e deep links não mudaram. Aba ativa: ícone, rótulo em `semiBold` e fundo `brandSurface`, com `selected` para o leitor de tela; nunca só cor.
- As demais telas empilham sobre as abas no `Stack` (`headerShown: false`): título e episódio, registro e histórico (`/tracking`), notificações, conquistas, minhas avaliações, configurações, editar perfil (`/edit-profile`), onboarding, perfil de amigo e as telas de autenticação. `Stack.Protected` protege o grupo autenticado; `auth/callback` fica fora.
- Os 9 destinos do antigo menu lateral foram distribuídos: notificações pelo sino do cabeçalho (Início, Amigos, Perfil); conquistas, minhas avaliações e configurações pelo hub Perfil; registro e histórico pela Minha Lista; sair da conta no hub Perfil, com `ConfirmDialog`. `UserDrawer` e `AppHeader` não existem mais.
- **Toda tela** usa `Screen` (área segura, fundo, margem `spacing.medium`) e `ScreenHeader` (título à esquerda, voltar acima quando empilhada, ações à direita). Nas cinco abas, o símbolo da marca fica **ao lado** do título, na mesma linha (spec `0033`). Nada fica acima do título além da navegação, e o título continua sendo o único `header`. As telas de autenticação usam `AuthScreen` (logo branco, título, formulário sem cartão), que também usa `Screen`.
- **Rolagem:** listas longas usam `FlatList`/`SectionList` dentro de `Screen scroll="none"` (busca, Amigos, perfil de amigo, notificações por dia, carrosséis). Formulários de autenticação e de perfil rolam pelo `Screen`; o detalhe do título tem `ScrollView` próprio (cabeçalho em sangria total). Listas paginadas por página (Minha Lista, minhas avaliações, histórico) renderizam as linhas da página atual.
- Abas de conteúdo (Séries/Filmes, seções da Minha Lista e de Amigos, perfil de amigo) usam `SegmentedControl` (`tablist`/`tab`).
- Estados de inicialização do app (sessão, conta, erro de inicialização, fonte) vivem em `_layout.tsx`, com `LoadingState fullscreen` (logo do splash) e o símbolo nos erros.

## 7. Movimento

Animações em `react-native-reanimated` (thread de UI), com os tokens `motion.duration` (`fast` 150, `base` 180, `exit` 200, `entrance` 220, `pulse` 900) e `motion.easing.standard` (ease-in-out). Hoje: entrada do cabeçalho do título (`entrance`, o movimento orquestrado da `0020`), entrada do toast (`base`), pulso do `Skeleton` e do logo no carregamento de tela cheia (`pulse`), fade do `ModalDialog`, saída do splash nativo (`entrance`; com fade no iOS) e `transition` das imagens do `expo-image` (`fast`).

Regras:

- Duração curta, só de tokens; animar opacidade e transformações, não layout; sem "piscar" constante.
- **Reduzir movimento:** toda animação consulta `useReducedMotion`/`useMotionDuration` (`src/lib/use-reduced-motion.ts`, sobre o `useReducedMotion` do Reanimated, lido na abertura do app). Ligado, cabeçalho do título, toast, diálogo, imagens, `Skeleton` e o logo do carregamento entram e saem instantâneos (o logo fica parado).
- `Animated` do React Native é proibido pelo lint. `expo-linear-gradient` é usado de forma funcional no hero do título.

## 8. Acessibilidade (obrigatório)

Meta declarada: alvos adequados, contraste e leitura por leitor de tela. **Nenhuma verificação com TalkBack ou VoiceOver foi registrada**, e não há lint de acessibilidade além do `eslint-config-expo`.

Regras:

- **Alvos de toque** de no mínimo 44×44px (`minimumTouchTarget`); use `hitSlop` só quando o visual precisar ser menor (hoje só o botão de fechar do toast).
- **Roles e labels** em todo controle só com ícone e em todo alternador. O código tem 164 `accessibilityRole` e 103 `accessibilityLabel`. Padrões em uso: `button`, `link`, `tab`/`tablist`, `radio`, `checkbox`, `header`, `alert`, `image`, `progressbar`.
- **Estados**: `accessibilityState` com `selected`, `checked`, `disabled`, `busy`, `expanded`. `Button`, `IconAction`, `SegmentedControl`, `Switch` e `Pagination` expõem os seus.
- **Campos**: primitivo `Input` com rótulo visível (ou `hideLabel` em buscas, mantendo o rótulo para o leitor), borda `borderStrong`, erro abaixo com `accessibilityRole="alert"` e repetido em `accessibilityHint`. Foco visível: `focusRing` (`brandSecondary`, 2 px; 6,20:1 sobre `surface`), também em `Button`, `Chip`, `Card`, `SegmentedControl` e `Pagination`.
- **Erro e sucesso** anunciados: o toast usa `accessibilityLiveRegion` `assertive` (erro) ou `polite` (sucesso); `FormMessage` usa `polite`.
- **Diálogos** usam `accessibilityViewIsModal`; fechar tem label ("Fechar janela").
- **Imagens**: `Poster` com fallback (título escrito sobre `surface`); dentro de uma linha que já diz o título ele é `decorative`; o fundo do título (`Backdrop`) nunca é anunciado.
- **Estado não pode depender só de cor.** Lacuna: o estado `selected` do `IconAction` se distingue visualmente só pela borda `brand` e pelo fundo `brandSurface` (o leitor de tela recebe `checked`).
- Testes: os primitivos aceitam `testID`, mas `mobile/` ainda não contém nenhum arquivo de teste (`*.test.*`, `*.spec.*`, `__tests__`); testes de componente são da `0022`.

## 9. Padrões de UX por tela

Regras obrigatórias para toda tela nova ou alterada (herdadas dos padrões do projeto e confirmadas no código).

**Feedback**

- **Erro de API, rede, carregamento, salvamento e saída da conta:** toast com `useToast().showError(message)` ou `useErrorToast(error, message)` de `mobile/src/providers/toast-provider.tsx`. Não renderize erro de API como texto inline e não crie outro mecanismo de toast, snackbar ou alerta de erro.
- **Validação de campo, limite de seleção e mensagem de sucesso:** inline, junto ao controle. Hoje o toast de sucesso existe (`showToast(message, 'success')`), mas nenhum código o chama; o sucesso fica inline (`FormMessage` com `tone="success"`, textos com `accessibilityLiveRegion`).
- **Tela que não renderiza sem dados:** toast **e** estado de erro no lugar do conteúdo, com ação "Tentar novamente". Nunca deixe tela em branco nem spinner infinito (padrão presente em `home`, `discovery-feed-section` e em 22 arquivos com a ação).

**Estados** (todo bloco que busca dados define os quatro)

| Estado | Padrão atual | Observação |
| --- | --- | --- |
| Carregando | `Skeleton` com a forma do conteúdo (`SectionState` com `skeleton` `carousel`, `rows`, `stills` ou `block`), com rótulo para o leitor | `LoadingState` só no layout raiz e no callback; nenhum `ActivityIndicator` fora de `ui` |
| Vazio | `EmptyState` com título, frase e, quando houver, uma ação ("Buscar pessoas", "Buscar títulos") | Um convite a agir, nunca só "nada aqui" |
| Erro | Toast + `ErrorState` no lugar do bloco, com "Tentar novamente" | Um bloco que falha não derruba a tela |
| Sucesso parcial / paginação | `Pagination` (página N de M), `onEndReached` em `FlatList`, `RefreshControl` em Amigos, perfil de amigo e notificações. Toda listagem que cresce com os dados da pessoa tem paginação, "carregar mais" ou `Carousel` horizontal; nunca desenha tudo em coluna (spec `0033`) | — |

O primitivo `SectionState` (`components/feedback/section-state.tsx`) junta os três estados por bloco. As capturas de cada estado estão em `.docs/design/captures/<tela>/{loading,empty,error}-375.png`; `npm run design:audit` confere manifesto, capturas e greps.

**Formulários**

- Campos de senha usam `AuthInput` com `secureTextEntry`, que já traz o alternador Mostrar/Ocultar com labels acessíveis.
- Validação com `react-hook-form` + `zod`; mensagem de erro do campo logo abaixo, em `error`.
- Botão de envio com `loading` enquanto envia; não bloqueie com spinner de tela inteira.
- `AuthInput` está acoplado ao `react-hook-form`; os demais campos usam o primitivo `Input`. Nenhum `TextInput` cru fora de `components/ui`.
- Formulário editável avisa antes de sair com mudanças não salvas (`usePreventRemove` + `ConfirmDialog` em editar perfil; `ConfirmDialog` ao sair do onboarding em edição).

**Confirmações destrutivas** usam sempre `ConfirmDialog` (botão com o nome da ação, nunca "OK"): sair da conta, remover amizade, remover título de lista, excluir lista, desmarcar assistido, excluir avaliação ou comentário, sair sem salvar.

**Copy e dados**

- Idioma **pt-BR** em toda a interface (inclusive `accessibilityLabel`). Datas com `toLocaleDateString('pt-BR')`.
- A mensagem não revela informação sensível: se um e-mail tem conta, IDs internos, rastros de erro. Em resposta 401, peça para entrar de novo.
- Microcopy de erro diz o que aconteceu e o que fazer em seguida ("Não foi possível carregar seu perfil. Tente novamente.").
- Dados reais só: nada de `lorem ipsum`, título fictício, contagem ou estatística simulada.

**Rotas existentes** (para orientar onde um padrão se aplica): autenticação (`index`, `sign-up`, `forgot-password`, `auth/callback`, `auth/reset-password`), `onboarding`, abas (`home`, `search`, `lists`, `social`, `profile`), `title/[provider]/[contentType]/[externalId]`, `episode/...`, `tracking`, `my-ratings`, `edit-profile`, `settings`, `social-profile/[accountId]`, `notifications`, `gamification`.

## 10. Conteúdo e tom

- Idioma: **pt-BR** na interface; esta documentação também.
- Tom direto e próximo ("Suas histórias começam aqui.", "Entre para acompanhar tudo o que você assiste."); evite jargão técnico e de marketing.
- Rótulos de ação com verbo: "Tentar novamente", "Criar e adicionar", "Confirmar saída".
- Datas e números no padrão `pt-BR`; datas de API em UTC, exibidas no fuso do aparelho.
- Não entregue placeholder, texto de template nem `lorem ipsum` em tela final.

## 11. Regras para wireframes

O arquivo `.docs/design/wireframes/reelix-visual-wireframes.html` guarda os wireframes visuais AS IS e TO BE (baseados nas specs de autenticação, onboarding, catálogo, tracking e listas).

- Toda tela adicionada ou alterada atualiza o arquivo **na mesma mudança**, incluindo o status AS IS/TO BE, as notas, os estados (carregando, vazio, erro) e os fluxos.
- Wireframe mostra estados reais: se a tela tem erro de API, mostre o toast e o estado "Tentar novamente"; não desenhe erro inline de API.
- Use valores de `tokens.ts` como referência de cor, espaçamento e raio. O CSS do arquivo hoje diverge deles (ver §13.2); o wireframe é ilustração, `tokens.ts` é a fonte.
- Sem dados inventados: use nomes e estados que o app realmente exibe, ou marque como exemplo.
- O arquivo permanece em `.docs/design/wireframes/`; este documento só o referencia.

## 12. Do / Don't

| Faça | Não faça |
| --- | --- |
| Usar `colors`, `spacing`, `typography`, `radii` e `fontFamily` de `tokens.ts` | Escrever `#FF3B30` ou `fontSize: 15` na tela |
| Texto `background` sobre botão `brand` | Texto branco sobre `brand` |
| Erro de API em toast + estado "Tentar novamente" | Erro de API como texto inline |
| Validação e sucesso inline | Toast para validação de campo |
| Alvo de 44px e `accessibilityRole`/`accessibilityLabel` em ícones | Botão de ícone sem label |
| `AuthInput` para senha (com Mostrar/Ocultar) | `TextInput` seguro sem alternador |
| SVGs do kit de marca como componentes | Glifo (`←`, `×`, `★`, `✎`, `▶`) no lugar de ícone do kit |
| Separar blocos por espaço e linha fina | Caixa `surface` em volta de cada seção |
| Estado por extenso ("Bloqueada, 2 de 3", "Nova") | Estado só por cor ou ponto |
| Usar o logo do kit na variante certa | Redesenhar ou recolorir o logo |
| Atualizar o wireframe junto com a tela | Mudar a tela e deixar o wireframe desatualizado |

## 13. Estado e lacunas

Fatos da auditoria de 2026-11-19 sobre `mobile/src` (12.496 linhas de TS/TSX).

### 13.1 Situação atual

| Item | Estado |
| --- | --- |
| Tokens centralizados | Sim, em `theme/tokens.ts`, com `lineHeights`, `letterSpacings`, `borderWidths`, `opacities`, `elevation`, `zIndices`, `motion`, `focusRing`, `iconSizes` (spec `0019`); JSON do kit gerado e verificado por `tokens:check` |
| Uso de `StyleSheet` | `StyleSheet.create` em 40 arquivos; sem biblioteca de estilo |
| Hex fora do `tokens.ts` | 0 (lint) |
| `fontSize` fora dos tokens | 0 (lint) |
| Paddings/margins numéricos | 0 (lint) |
| `width`/`height`/`min*`/`max*` numéricos | 0 (lint) |
| `lineHeight` | Token `lineHeights`; 0 literais |
| Sombra, elevação, duração, `zIndex` | Tokens `elevation`, `motion`, `zIndices`; 0 literais |
| Tema | Só escuro; retrato; sem breakpoints nem tablet |
| Animação | `reanimated` com reduzir movimento; `Animated` do RN proibido |
| Bibliotecas instaladas sem uso | Nenhuma conhecida (`expo-symbols`, `@expo/ui`, `expo-glass-effect` removidas pela `0019`) |
| Acessibilidade | Roles, labels e `accessibilityState` embutidos nos primitivos; `testID` aceito, sem testes; reduzir movimento consultado por `useReducedMotion` |
| Alerta nativo | 0 `Alert.alert` (lint); confirmação é `ConfirmDialog` |
| Ilustrações e ícones sem uso | `ui/splash-screen.svg`, 9 ícones de gênero e 6 ícones de navegação, mantidos como reserva do kit |
| Glifos no lugar de ícones | 0: estrelas são `RatingStars` (SVG); `←` e `×` são `Icon` |
| Eyebrow, `·`, `<Image` e `ActivityIndicator` fora de `ui` | 0 (`npm run design:audit`) |
| Telas em `Screen` | 23 de 23 rotas (`design:audit`; inclui `+not-found`, spec `0025`, `/account`, spec `0027`, e `/blocked-people`, spec `0030`) |

### 13.2 Divergências entre fontes

| Tema | `tokens.ts` / código | Outra fonte |
| --- | --- | --- |
| Erro × destaque | Resolvido: `error` `#FF7AA8` ≠ `brandSecondary` `#FF6B5E` | — |
| Borda × superfície | `border` = `surfaceElevated` (decorativo); campos usam `borderStrong` 3,53:1 | — |
| Cor neutra | Resolvido: `neutral` em `tokens.ts` | — |
| Tipografia | Resolvido (`0026`): Plus Jakarta Sans em 5 pesos (400 a 800), como no mood board | — |
| Fallback de fonte | Nenhum | O JSON gerado não declara mais fallback; docs antigas falavam em fallback do sistema |
| Paleta do mood board | Resolvido (`0026`): `brand` `#FF3B30`, `brandSurface` `#3B0F10`, `background` `#0F0F10`; `#B91C1C` é o tom profundo do gradiente do símbolo (só no kit de marca) | — |
| Navegação | Resolvido: barra inferior de 5 abas (Início, Buscar, Minha Lista, Amigos, Perfil) | O mood board mostra 4 abas (Início, Explorar, Minha Lista, Perfil); Amigos virou aba por ser uma das três tarefas do app |
| Wireframes | `surface` `#1A1A1E`, `surfaceElevated` `#2A2A2E`, `textSecondary` `#B8B8BD`, `success` `#9ADDAA` | CSS do HTML usa `#10141B`, `#202D36`, `#29323B`, `#A1A1AA`, `#B7F34A` |
| Raios | Resolvido: o JSON gerado tem `extraSmall` | — |
| Assets do Expo | Resolvido: removidos pela `0019` | — |

Mapa de nomes entre `tokens.ts` e o JSON antigo: `DESIGN_SYSTEM.md` §3.3.

### 13.3 Pendências e decisões em aberto

- [x] Fundação de tokens e primitivos (spec `0019`, 2026-11-29). A refatoração visual das telas segue na `0020`; este documento não define identidade nova.
- [x] `error` com cor própria (`#FF7AA8`, rosa), distinta de `brandSecondary` e `brand` (verificado por `tokens:check`).
- [x] Tokens de `lineHeight`, sombra/elevação, duração de animação e `zIndex`.
- [x] Padrão único de confirmação destrutiva: `ConfirmDialog` em todo o app (`0020`).
- [x] `←`, `×` e `★◐☆` substituídos por `Icon` e `RatingStars`.
- [x] Reduzir movimento tratado (`useReducedMotion`). [ ] Testar escala de fonte do sistema em dispositivo.
- [x] Borda de campo avaliada (`borderStrong` 3,53:1, 1.4.11). [ ] Medir contraste de texto sobre imagem e com `opacity`.
- [x] Área segura em toda tela via `Screen` (`0020`).
- [ ] Testar com TalkBack/VoiceOver e adicionar `testID` onde houver teste de UI (a `0020` validou por capturas web e `design:audit`; leitura por leitor de tela segue manual, `0023`).
- [ ] Definir se web (`react-native-web` instalado, `web.output: "server"`) é alvo de design; hoje nada no código ou nesta documentação o trata como tal.
- [x] `design-tokens.json` gerado de `tokens.ts`. [ ] Sincronizar o CSS dos wireframes.

## 14. Referências

- `mobile/src/theme/tokens.ts`: tokens em uso.
- `mobile/assets/brand/README.md` e `mobile/assets/brand/docs/design-tokens.json`: catálogo e tokens do kit.
- `mobile/assets/brand/avatars/README.md`: avatares.
- `.docs/design/visual_identity.png`: mood board.
- `.docs/design/wireframes/reelix-visual-wireframes.html`: wireframes.
- `DESIGN_SYSTEM.md`: componentes e contrato.
