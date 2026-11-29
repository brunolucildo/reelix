# Plano de design — Refatoração visual das telas

- **Status:** aprovado pelo usuário em 2026-11-29 (sem ajustes); implementado em 2026-11-29 (`npm run design:audit` verde, 20/20 telas)
- **Slug:** design-refatoracao-visual-das-telas
- **Spec:** `.specs/0020-design-refatoracao-visual-das-telas.md`
- **Data:** 2026-11-29
- **Base:** tokens e primitivos da `0019` (`mobile/src/theme/tokens.ts`, `mobile/src/components/ui`), mood board `.docs/design/visual_identity.png`, decisões D7 (identidade preservada), Q3/Q6 (só escuro, retrato) e Q4 (cinco abas).

## 1. Assunto, público e trabalho principal

App brasileiro de filmes e séries. Quem usa abre o app no celular, à noite, entre um episódio e outro, para três coisas, nesta ordem de frequência: **registrar** o que acabou de ver, **descobrir** o próximo e **compartilhar** com amigos (a marca já diz isso: "Track. Discover. Share."). O vocabulário vem do cinema: sessão, rolo, película, créditos, temporada, episódio. É daí que sai o traço memorável. Não é uma paleta nova nem um enfeite: é o próprio "R" do logo, que tem uma tira de película.

## 2. Cor

A identidade está fixada (D7): superfícies quase pretas e o vermelho-rosa `#FF2D55`. O mood board usa um vermelho mais alaranjado (`#FF3B30`), mas o código, o brand kit e o contraste já verificado são do `#FF2D55`, então ele fica. Não entra cor nova; o trabalho é **dar papéis**, porque hoje tudo é `surface` com o mesmo raio.

| Nome | Hex (token) | Papel |
| ---- | ----------- | ----- |
| Sala escura | `#080B0F` (`background`) | Fundo de toda tela. É o "escuro da sala"; nada fica em cima dele sem motivo |
| Poltrona | `#1A1A1E` (`surface`) | Só para o que é **objeto**: pôster sem imagem, campo de formulário, diálogo, linha de lista selecionável. Seção de tela não ganha cartão |
| Película | `#FF2D55` (`brand`) | Ação primária, item ativo da barra de abas e o progresso de episódios. Nunca em texto corrido nem em fundo de seção |
| Tela apagada | `#35131D` (`brandSurface`) | Fundo do item ativo da aba e dos quadros já vistos da tira de película |
| Créditos | `#B8B8BD` (`textSecondary`) | Metadado (ano, duração, temporada), nunca título |
| Aviso | `#FF7A59` (`error`) | Só erro e ação destrutiva (aprovada na revisão de Design da `0019`, ainda pendente) |

Regras: texto sobre imagem passa por um scrim calculado (`overlayScrim` `#080B0FB8`, verificado no pior caso com fundo branco, ≥ 4,5:1, R7); estado não depende só de cor (texto ou ícone junto, R11/R12).

## 3. Tipografia

Uma família só: **Sora** (D7; o mood board mostra Plus Jakarta Sans, mas a fonte carregada e documentada é a Sora). A personalidade vem do uso, não de uma segunda fonte.

| Papel | Token | Uso |
| ----- | ----- | --- |
| Título de tela | `display` 32/40, `extraBold`, `tight` (-0,8) | Um por tela, à esquerda, é o `header` acessível (R18). Na Home, é o nome da seção ativa ("Séries"/"Filmes"), não "Bem-vindo" |
| Título de título | `title` 28/36, `bold` | Nome do filme/série no hero do detalhe |
| Seção | `section` 18/24, `semiBold` | "Continuar assistindo", "Em alta". Sem eyebrow acima |
| Corpo | `body` 15/22, `regular` | Sinopse, comentários; linha ≤ 80 caracteres (largura do telefone já garante; em 768 a coluna fica limitada) |
| Metadado | `bodySmall` 14/20, `medium`, `textSecondary` | Ano, duração, "T2 E4" |
| Número | `caption`/`body` com `fontVariant: tabular-nums` (`Text numeric`) | Notas, contagens, datas do calendário, progresso "4 de 10" |

Cortes: o token `eyebrow` (11, caixa-alta, espaçado) sai das telas (22 ocorrências hoje); fica só se algum uso real sobrar e for justificado. Meta strings com `·` viram linhas de metadado com espaço ou dois `Text` separados; na tira de episódios a separação é visual.

## 4. Layout e navegação

Alinhamento: **tudo à esquerda**, inclusive títulos de tela e estados vazios (centralizado só no diálogo). Margem lateral `medium` (16). Ritmo vertical `large` (24) entre seções e `small` (8) dentro da seção. Raio por hierarquia, não um só: pôster `small`, campo e botão `medium`, diálogo `large`.

### 4.1 Barra de abas (Q4, opção B)

Cinco abas sempre visíveis; o sino (com contador) e o avatar ficam no cabeçalho de **Início** e **Perfil**. Os 9 destinos do menu lateral ficam a no máximo 2 toques de Início:

| Destino de hoje | Onde fica | Toques |
| --------------- | --------- | ------ |
| Meu perfil, Configurações, Conquistas, Minhas avaliações | aba **Perfil** (configurações, conquistas e avaliações como linhas) | 1–2 |
| Favoritos, Minhas listas, Quero assistir | aba **Minha Lista** (controle segmentado: Acompanhando, Quero assistir, Favoritos, Listas) | 1–2 |
| Acompanhamento | aba **Minha Lista**, segmento "Acompanhando" (padrão) | 1 |
| Amigos e atividades | aba **Amigos** | 1 |
| Notificações | sino no cabeçalho de Início | 1 |

As rotas públicas não mudam (`/home`, `/search`, `/lists`, `/tracking`, `/social`, `/profile`, `/settings`, `/gamification`, `/my-ratings`, `/notifications`, deep links e `reelix://auth/callback`): as abas vivem num grupo de rotas `(tabs)`, que não entra na URL, e `Stack.Protected` continua protegendo o grupo. O menu lateral (`UserDrawer`) e o `AppHeader` saem. Item ativo da aba: ícone preenchido + rótulo em `semiBold` + fundo `brandSurface`; nunca só cor. Alvo ≥ 44 em cada aba.

### 4.2 Wireframes (375 de largura)

Início — o que está em curso primeiro, descoberta depois:

```text
┌─────────────────────────────────┐
│ Séries            🔔3   (avatar)│  título da tela = segmento ativo
│ [ Séries | Filmes ]             │  SegmentedControl
│                                 │
│ Continuar assistindo            │  seção (sem eyebrow)
│ ┌──────┐┌──────┐┌──────┐        │  FlatList horizontal
│ │pôster││pôster││pôs…  │        │
│ └──────┘└──────┘└──────┘        │
│ ▮▮▮▮▯▯▯▯ T2 E5 de 8              │  ← tira de película (traço memorável)
│                                 │
│ Esta semana                     │  calendário: dia por Intl, números tabulares
│ qua 3  The Bear  T3 E1          │
│ sex 5  Severance T2 E8          │
│                                 │
│ Em alta                         │
│ ┌────┐┌────┐┌────┐┌────┐        │
├─────────────────────────────────┤
│ Início Buscar MinhaLista Amigos Perfil │ abas
└─────────────────────────────────┘
```

Detalhe do título — o pôster é o protagonista e entra uma vez (momento orquestrado):

```text
┌─────────────────────────────────┐
│ ‹                                │  voltar sobre o scrim
│        backdrop (scrim)          │
│ ┌──────┐ Duna: Parte Dois        │  título sobre scrim ≥ 4,5:1
│ │pôster│ 2024  2h46  Ficção      │  metadado
│ └──────┘                         │
│ [ Marcar como assistido ] [♡] [+]│  ação primária + ícones rotulados
│                                 │
│ Sinopse (≤ 80 car./linha)        │
│                                 │
│ Sua nota   ★★★★☆  (RatingStars)  │
│ Média pública 4,2 · 128          │  números tabulares
│                                 │
│ Comentários                      │
│ Ana  "Oculto: contém spoiler"    │
│      [ Mostrar spoiler ]         │
└─────────────────────────────────┘
```

Minha Lista / Acompanhando — a tira de película como linha de progresso:

```text
┌─────────────────────────────────┐
│ Minha Lista                      │
│ [Acompanhando|Quero assistir|…]  │  SegmentedControl rolável
│                                 │
│ ┌────┐ Severance                 │  FlatList virtualizada
│ │pôst│ T2 · próximo: E9           │
│ └────┘ ▮▮▮▮▮▮▮▮▯▯ 8 de 10        │  tira = progresso real da temporada
│ ┌────┐ The Bear                  │
│ │pôst│ T3 · próximo: E2           │
│ └────┘ ▮▯▯▯▯▯▯▯▯▯ 1 de 10        │
├─────────────────────────────────┤
│ abas                             │
└─────────────────────────────────┘
```

Perfil — uma lista de seções, sem cartões empilhados:

```text
┌─────────────────────────────────┐
│ Perfil                    🔔     │
│ (avatar) Ana Souza               │
│          Perfil público          │  estado por texto
│ [ Editar perfil ]                │
│                                 │
│ Conquistas          7 de 24  ›   │  linhas de 56 px, alvo ≥ 44
│ Minhas avaliações       42   ›   │
│ Configurações               ›   │
│                                 │
│ Dados do catálogo: TMDB          │  créditos
│ [ Sair da conta ]                │  ConfirmDialog
└─────────────────────────────────┘
```

Entrada — sem cartão em volta do formulário; o logo faz o papel de hero:

```text
┌─────────────────────────────────┐
│                                 │
│  (R) reelix                      │  logo do kit, à esquerda
│  Registre o que você assiste.    │  uma frase, sem slogan em inglês
│                                 │
│  E-mail                          │  Input, autoComplete=email
│  [                         ]     │
│  Senha                           │
│  [                         ] 👁  │
│  Esqueci minha senha             │  link
│                                 │
│  [ Entrar ]                      │  Button com loading
│  Criar conta                     │
└─────────────────────────────────┘
```

## 5. Princípios

1. **A sala fica escura.** Fundo `background` em toda tela; superfície só para objetos (pôster, campo, diálogo). O conteúdo (pôsteres) traz a cor; a interface não compete com ela.
2. **O que está em curso vem antes do que é novidade.** Em Início e em Minha Lista, a primeira coisa é o episódio seguinte; descoberta vem depois.
3. **Um título por tela, à esquerda, e nada acima dele.** Sem eyebrow, sem saudação.
4. **Estado nunca em branco.** Cada bloco com dados tem `Skeleton` com a forma do conteúdo, `EmptyState` que convida a uma ação e `ErrorState` que diz o que fazer, mais toast; uma seção que falha não derruba as outras.
5. **Cada ação tem um nome só.** "Marcar como assistido" no botão gera "Marcado como assistido" no toast; ações destrutivas dizem o que destroem ("Excluir lista", "Remover amizade") e passam por `ConfirmDialog`.

## 6. O traço memorável e o momento orquestrado

- **Traço memorável (único): a tira de película como progresso de episódios.** Os quadros da tira do "R" do logo viram o indicador de progresso de uma temporada: um quadro por episódio, vistos em `brand`, não vistos em `brandSurface`, com o texto "8 de 10" ao lado (o estado não depende da cor) e `accessibilityRole="progressbar"` com valor. Aparece em Início (continuar assistindo), Minha Lista e no detalhe da série. Temporadas com mais de 12 episódios mostram 12 quadros proporcionais. É o primitivo novo `FilmStripProgress` (com `ProgressBar` para o caso geral). Nenhum outro elemento ganha ousadia.
- **Momento orquestrado (único): a entrada do hero do título.** Ao abrir o detalhe, o backdrop aparece com opacidade e o pôster sobe 8 px em `motion.duration.entrance` (220 ms), uma vez, com `transform`/`opacity` só. Com "reduzir movimento" ligado, tudo aparece parado. Fora isso, movimento só responde a ação (pressionado, toast, diálogo, abrir/fechar).

## 7. Revisão contra o brief (default × escolha)

| Decisão | Default ou escolha | Por quê |
| ------- | ------------------ | ------- |
| Fundo quase preto + um acento vermelho | Default do mercado, **exigido pelo brief** (D7) | A identidade é fixa; o que muda é o papel de cada cor (§2) |
| Uma família (Sora) | Escolha do brief | Personalidade pelo peso e pelo ritmo, não por fonte extra |
| Tira de película como progresso | **Escolha** | Vem do logo e do assunto; substitui a barra genérica onde o progresso é de episódios |
| Hero do título com entrada única | **Escolha** | O pôster é o objeto mais característico do assunto |
| Abas inferiores | Default de app, decisão do usuário (Q4) | Destinos visíveis; "compartilhar" ganha aba |
| Cartões idênticos em toda seção | **Cortado** | Seções viram listas e carrosséis sobre o fundo; cartão só para objeto |
| Eyebrow em caixa-alta | **Cortado** | 22 ocorrências saem; o título de seção basta |
| Meta com `·` | **Cortado** | Metadado em linha com espaço ou em `Text` separados |
| `→` em botão, gradiente decorativo | **Cortado** | O gradiente que fica é o scrim funcional do hero |
| Entrada fade-slide em toda seção, hover em todo cartão | **Cortado** | Só o hero; o resto só responde a ação |
| Numeração 1/2/3 | Só no onboarding | É a única sequência real (R4) |
| Centralizar telas vazias e de entrada | **Cortado** | Tudo à esquerda; centralizado só em diálogo |

## 8. Listas, rolagem e imagens (R17)

- `FlatList` (com `keyExtractor`): carrosséis da Home, resultados da busca, Amigos (feed, pedidos, amigos), perfil de amigo; `SectionList` nas notificações (agrupadas por dia).
- Ajuste na implementação: segmentos paginados por página pela API (acompanhando, quero assistir, favoritos, listas e itens, minhas avaliações, histórico, comentários) renderizam só as linhas da página atual com `Pagination`, dentro do `Screen`; não há lista longa a virtualizar. As conquistas viraram lista de linhas (uma por conquista, com estado por extenso), não grade.
- A tela de editar perfil saiu do hub para a rota `/edit-profile` (o hub ocupa `/profile`).
- `ScrollView` permitida (≤ 3, justificadas): formulário de entrada/cadastro/recuperação (conteúdo curto com teclado), formulário de edição de perfil, e o detalhe do título (composição fixa; comentários paginados dentro com limite).
- `Poster` e `UserAvatar` em `components/ui`, com dimensões explícitas, fallback e rótulo (ou decorativos e ocultos ao leitor de tela). Nenhum `<Image` fora de `ui`.

## 9. Copy (R15)

Voz ativa, frase em caixa normal, sem desculpas no erro. Revisão por tela entra no PR de cada grupo, com antes/depois. Exemplos de direção:

| Onde | Hoje | Proposta |
| ---- | ---- | -------- |
| Erro de carga na Home | "HTTP 500" | "Não deu para carregar Em alta. Verifique a conexão e tente de novo." + "Tentar novamente" |
| Acompanhando vazio | (tela em branco) | "Nada em andamento ainda. Busque uma série e marque o primeiro episódio." + "Buscar séries" |
| Busca sem resultado | — | "Nenhum título para "zzzz". Confira a grafia ou busque pelo título original." |
| Amigos vazio | — | "Você ainda não segue ninguém. Busque pessoas pelo nome de exibição." + "Buscar pessoas" |
| Confirmar exclusão | "Confirmar" | "Excluir lista" / "Cancelar" |

## 10. Acessibilidade e a auditoria de R21

Aplicam-se (verificadas por tela no checklist do PR): rótulo e role em controles; ação = botão e navegação = link; imagem com rótulo ou decorativa; região viva para atualização assíncrona; um `header` por tela; foco visível e não coberto pela barra de abas; tipo de teclado, `autoComplete` e colar liberado; erro junto ao campo e foco no primeiro inválido; loading no envio; aviso ao sair com alterações (`usePreventRemove`); reduzir movimento; só `transform`/`opacity` animados; números tabulares; datas e números por `Intl` via `lib/format`; texto longo, vazio e truncamento; dimensões de imagem; virtualização; termo de busca na rota; confirmação destrutiva; alvo ≥ 44; alternativa a gesto; safe area por `Screen`; `userInterfaceStyle: dark` declarado; pressionado e foco evidentes.

Não se aplicam (motivo: são do navegador/CSS, sem equivalente no React Native): `transition: all`, `touch-action`, `text-wrap: balance`, `preconnect`, `meta color-scheme`, `beforeunload`.

`autoFocus`: nenhum campo abre com foco automático; a exceção possível é a busca, ao tocar na aba Buscar (a intenção é digitar), e fica registrada se for usada.

## 11. Ordem de execução e entregas

Cada grupo é um commit (ou PR) com capturas antes/depois em 375 e 768 (Expo web, via Playwright), wireframe atualizado e checklist:

1. Linha de base de §10 da spec e capturas "antes".
2. Navegação: grupo `(tabs)`, barra de abas, cabeçalho com sino e avatar; saem `UserDrawer` e `AppHeader`.
3. Primitivos novos: `Poster`, `FilmStripProgress`, `ProgressBar`, `RatingStars`, `SectionHeader` (contrato do `DESIGN_SYSTEM.md` §4).
4. Telas, na ordem da spec: entrada, Início, busca, detalhe e episódio, Minha Lista (acompanhando e listas), minhas avaliações, Amigos e perfil de amigo, notificações, conquistas, perfil e configurações, onboarding.
5. `scripts/audit-screens.mjs` + `npm run design:audit` (manifesto das 19 telas, capturas dos 3 estados, greps de §10).
6. `DESIGN.md` (§1, §5, §6, §7, §9, §13), `DESIGN_SYSTEM.md` e o wireframe.

Limites deste ambiente: não há emulador Android aqui. As capturas e a verificação visual saem do Expo web com Playwright; o roteiro com TalkBack e fonte grande no Android fica como QA manual seu, como na `0018` e na `0019`.

## 12. Riscos

- **Escopo grande (19 telas):** entregas por grupo, cada uma com gates verdes.
- **Abas e rotas:** o grupo `(tabs)` não muda URLs; conferir deep links das notificações e o callback de autenticação a cada passo.
- **Sem testes do mobile até a `0022`:** gates de lint, tipos, `tokens:check`, `design:audit` e capturas por tela.
