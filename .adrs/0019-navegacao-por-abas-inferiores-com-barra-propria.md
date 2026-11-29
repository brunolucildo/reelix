# 0019 — Navegação por cinco abas inferiores com barra própria em JS

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0020` (`.specs/0020-design-refatoracao-visual-das-telas.md`, R2, Q4 opção B) e plano `.plans/design-refatoracao-visual-das-telas-plan.md`; complementa o ADR 0016 (primitivos e tokens)

## Contexto

Até a `0019`, o app não tinha navegação persistente: o `AppHeader` (logo, busca, sino) existia só na Home, e os 9 destinos da conta (Minha Lista, acompanhamento, Amigos, notificações, conquistas, avaliações, perfil, configurações, sair) ficavam num menu lateral próprio (`UserDrawer`, um `Modal` animado). As telas internas tinham apenas um botão de voltar com atalho para a Home. As três tarefas do app (registrar, descobrir, compartilhar) não estavam visíveis a partir de nenhuma tela. Na `0020` o usuário escolheu abas inferiores (Q4, opção B) com cinco destinos: Início, Buscar, Minha Lista, Amigos e Perfil.

Restrições: rotas públicas e deep links não podem mudar (`/home`, `/search`, `/lists`, `/social`, `/profile`, notificações com `deepLink`, `reelix://auth/callback`); `Stack.Protected` continua protegendo o grupo autenticado; o app roda também no Expo web (capturas da `0020`); a aba ativa não pode depender só de cor e precisa de alvo ≥ 44 px.

## Decisão

1. **Grupo de rotas `app/(tabs)/`** com `Tabs` de `expo-router/tabs` e as cinco telas (`home`, `search`, `lists`, `social`, `profile`). O grupo não entra na URL, então as rotas públicas e os deep links ficam iguais; o `Stack` raiz mantém `Stack.Protected` em volta de `(tabs)` e das telas empilhadas (título, episódio, acompanhamento, notificações, conquistas, avaliações, configurações, `edit-profile`, onboarding, perfil de amigo).
2. **Barra própria em JS** (`components/navigation/tab-bar.tsx`, passada em `tabBar`), não `NativeTabs`: ícones do kit, rótulo sempre visível, aba ativa com ícone, rótulo `semiBold` e fundo `brandSurface`, `accessibilityRole="tab"` com `selected`, alvo ≥ 44 px e área segura inferior. A navegação usa `navigateToTab` e o evento `tabPress` do `emitter` (`BottomTabBarProps` do expo-router 58).
3. **Cabeçalho por tela** (`ScreenHeader`) em vez de cabeçalho global: título à esquerda, voltar acima nas telas empilhadas, ações à direita (`HeaderActions`: sino com não lidas e, na Home, avatar).
4. **Destinos do menu redistribuídos:** notificações pelo sino; conquistas, minhas avaliações e configurações pelo hub Perfil; registro e histórico pela Minha Lista; sair da conta no hub Perfil com `ConfirmDialog`. O perfil editável ganhou rota própria (`/edit-profile`), porque `/profile` virou o hub da aba. `UserDrawer` e `AppHeader` foram removidos; o `BackButton` perdeu o atalho "Ir para Home".

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Manter drawer + `AppHeader` só na Home (Q4, opção A) | Menor custo, sem mudar o `_layout` | 9 destinos escondidos, telas internas sem cabeçalho comum, "compartilhar" invisível | Rejeitada pelo usuário na Q4 |
| `NativeTabs` (`expo-router/unstable-native-tabs`) | Barra nativa (UITabBar / BottomNavigationView), aparência de plataforma | API ainda instável no SDK 58; no web cai para outra implementação; estilo da aba ativa limitado (sem fundo `brandSurface` nem fonte Sora); ícones exigem SF Symbols/drawables em vez dos SVGs do kit | A barra precisa seguir a identidade e ser igual no web, onde a `0020` é validada |
| `@react-navigation/bottom-tabs` direto | API conhecida | Dependência nova paralela ao expo-router, que já expõe `Tabs` | Sem ganho sobre `expo-router/tabs` |
| Quatro abas como no mood board (sem Amigos) | Igual à referência visual | "Compartilhar" é uma das três tarefas do app e ficaria escondida | O mood board não é especificação (`DESIGN.md` §1) |

## Consequências

- Positivas: as três tarefas ficam a um toque de qualquer aba; todo destino antigo está a no máximo 2 toques da Home; rotas e deep links não mudaram; a barra é igual no Android, iOS e web e segue os tokens.
- Negativas: a barra em JS não herda gestos e efeitos nativos (por exemplo, o "liquid glass" do iOS 26) e precisa ser mantida pelo time; telas de aba não têm voltar, então o retorno à Home é pela aba Início.
- Impacto em código, operação e time: `_layout.tsx` registra o grupo `(tabs)` e `edit-profile`; links internos para o editor de perfil usam `/edit-profile`; `DESIGN.md` §6 e `DESIGN_SYSTEM.md` §5.2 descrevem a navegação; a `0023` cobre a navegação por abas nos testes E2E.
