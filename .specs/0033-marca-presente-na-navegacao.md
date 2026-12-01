# 0033 — Marca presente na navegação: logo nas abas, nos carregamentos e nos estados

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** rascunho
- **Slug:** marca-presente-na-navegacao
- **Data:** 2026-12-01
- **Atualizado em:** 2026-12-01
- **Owner:** Usuário
- **Relacionados:** spec `0026` (símbolo, paleta e fonte; ADR 0023), spec `0020` (cabeçalho e abas; ADR 0019), spec `0025` (página não encontrada), spec `0019` (primitivos), `mobile/assets/brand/` (kit), `src/components/ui/loading-state.tsx`, `src/components/navigation/screen-header.tsx`, `src/components/ui/empty-state.tsx`, `src/app/_layout.tsx`, `src/features/profile/components/profile-hub.tsx`, `app.json` (splash)

## 1. Escopo

### Dentro do escopo

- **Abas:** símbolo R do kit ao lado do título no `ScreenHeader` das cinco abas (Início, Buscar, Minha Lista, Amigos, Perfil).
- **Carregamento de tela cheia:** `LoadingState variant="fullscreen"` passa a mostrar o logo vertical (a mesma peça do splash) com pulso suave e o texto abaixo. Vale para fonte, sessão e conta em `_layout.tsx` e para todo outro uso de `fullscreen`.
- **Splash → app sem salto:** o splash nativo fica na tela até a fonte carregar e é trocado pelo carregamento de tela cheia com o mesmo logo, no mesmo tamanho e com o mesmo fundo.
- **Erro de tela cheia:** "Não foi possível iniciar o Reelix" e "Não foi possível carregar a tipografia do Reelix." com o símbolo acima do texto.
- **Página não encontrada e estados vazios:** a ilustração dos `EmptyState` com `illustration` passa a ser o símbolo da marca. Isso inclui a página não encontrada.
- **Rodapé do Perfil:** logo branco e "Versão X.Y.Z" no fim do hub Perfil.
- Documentação: `DESIGN.md` (§5 marca, §6 cabeçalho, §7 movimento), `DESIGN_SYSTEM.md` (contrato de `LoadingState`, `ScreenHeader`, `EmptyState`) e `assets/brand/README.md` (onde cada peça é usada). Recaptura das telas afetadas.

### Fora do escopo

- Redesenhar símbolo, logos, paleta ou fonte: o kit aprovado na `0026` é usado como está.
- Novas ilustrações ou novas peças geradas por `brand:generate`, além das que já existem.
- Marca nas telas empilhadas (título, episódio, notificações, configurações, conquistas etc.): elas mantêm o cabeçalho atual.
- Carregamentos inline (spinner em seção, botão, `IconAction`, paginação) e `Skeleton`: continuam como estão.
- Tela de exclusão agendada (`PendingDeletionScreen`), telas de autenticação (já têm o logo) e tema claro.
- Mudar texto, layout ou navegação além do que está listado acima.
- Splash e ícone nas lojas: o build de release é da `0029`.

## 2. Contexto

Depois da entrada, o nome Reelix e o logo não aparecem mais. Hoje a marca está só em `AuthScreen` (`logo-white.svg`) e no splash nativo (`app.json`, `logo-vertical.png`). O `ScreenHeader` mostra só o título da tela ("Séries", "Buscar", "Perfil"), e a `0020` definiu que "nada fica acima do título além da navegação". Os carregamentos de tela cheia (`_layout.tsx`) são um `ActivityIndicator` vermelho sobre fundo escuro. Como o app não segura o splash (`expo-splash-screen` não é chamado em `src`), o logo some e um spinner genérico aparece em seguida. Os estados vazios usam uma ilustração neutra (`ui/empty-state.svg`). O único lugar com o nome durante o uso é a aba do navegador no web (`DocumentTitle`, "… | Reelix").

O usuário pediu (2026-12-01) para "abraçar a marca": logo, nome e imagens nas telas de carregamento e durante a navegação. Também escolheu onde aplicar:

- símbolo em todas as abas;
- carregamento com logo e pulso;
- marca no erro de tela cheia, na página não encontrada e nos estados vazios;
- rodapé com versão no Perfil.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Toda pessoa que usa o app, logada (abas, Perfil, vazios) ou não (abertura, erro, não encontrada) |
| Decisão ou ação que muda | A pessoa reconhece em qual app está em todo momento da navegação; a abertura do app parece uma só peça, do splash à primeira tela |
| Resultado esperado       | Marca visível nas 5 abas, em todo carregamento e erro de tela cheia, nos vazios com ilustração e no Perfil, sem perder acessibilidade nem contraste |
| Métrica de sucesso       | Usuário aprova as capturas; nenhuma tela de aba sem marca; zero salto visual entre o splash e o carregamento (verificado em aparelho); `design:audit`, Jest e E2E verdes |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Um componente de marca reutilizável (símbolo e logo nas variantes do kit) com tamanho só de tokens. É decorativo por padrão (escondido do leitor de tela) e ganha `accessibilityLabel="Reelix"` quando é a única menção à marca na tela | Must | Given o componente em modo decorativo, Then o leitor de tela não o anuncia; Given em modo rotulado, Then anuncia "Reelix"; nenhum tamanho fixo fora de `tokens.ts` (lint) |
| R2  | As 5 abas mostram o símbolo à esquerda do título, na mesma linha e alinhado verticalmente ao texto. Telas empilhadas não mostram. O título continua sendo o único `header` | Must | Given cada aba, When abre, Then o símbolo está visível ao lado do título; Given uma tela empilhada (ex.: título), Then não há símbolo; teste Jest do `ScreenHeader` com e sem marca |
| R3  | O símbolo no cabeçalho é decorativo e não muda o que o leitor de tela anuncia nem a ordem de foco | Must | Given leitor de tela numa aba, When percorre o cabeçalho, Then ouve o título e as ações, sem "imagem" nem "Reelix" extra; axe sem violação nova no E2E |
| R4  | O cabeçalho com símbolo não corta nem empurra o título nem as ações à direita em 375 px e com a fonte do sistema no máximo | Must | Given 375 px e o maior título de aba ("Minha Lista"), Then o título não é cortado e as ações mantêm alvo ≥ 44 px; `design:audit` passa |
| R5  | `LoadingState variant="fullscreen"` mostra o logo vertical centralizado, com o texto (quando houver) abaixo e anunciado em `polite`. O logo pulsa em opacidade com os tokens de movimento | Must | Given o carregamento de sessão, Then o logo vertical e "Carregando sua sessão" aparecem e o texto é anunciado; teste Jest do `LoadingState` |
| R6  | Com "reduzir movimento" ligado, o logo do carregamento fica parado | Must | Given `useReducedMotion` verdadeiro, Then nenhuma animação é iniciada (teste Jest) |
| R7  | O carregamento inline (`variant="inline"`) não muda | Must | Given `LoadingState` sem `variant`, Then continua o spinner com texto; testes existentes passam sem alteração de expectativa |
| R8  | O splash nativo fica até a fonte carregar (ou falhar) e é escondido quando a primeira tela do app desenha. O carregamento de tela cheia usa o mesmo logo, a mesma largura (`imageWidth` do `app.json`, 220) e o mesmo fundo (`#0F0F10`), sem salto de posição | Must | Given abertura a frio no Android (APK de desenvolvimento), Then não aparece spinner genérico entre o splash e o carregamento e o logo não muda de tamanho nem de lugar (registro em vídeo ou sequência de capturas) |
| R9  | Se a fonte não carregar, o splash é escondido do mesmo jeito e a tela de erro aparece: o app nunca fica preso no splash | Must | Given `useFonts` com erro, Then o splash é escondido e a tela de erro aparece; teste Jest com `expo-splash-screen` simulado |
| R10 | Os erros de tela cheia em `_layout.tsx` (inicialização e fonte) mostram o símbolo acima do título. O texto e o botão "Tentar novamente" não mudam | Must | Given erro de inicialização, Then símbolo, título, mensagem e "Tentar novamente" aparecem; o título continua com `header` e o de fonte com `alert` |
| R11 | `EmptyState` com `illustration` mostra o símbolo da marca no lugar de `ui/empty-state.svg`, decorativo e no tamanho de token. Isso inclui a página não encontrada | Must | Given a página não encontrada e cada tela com vazio ilustrado, Then aparece o símbolo; `EmptyState` sem `illustration` não muda; leitor de tela não anuncia a imagem |
| R12 | O hub Perfil termina com o logo branco e "Versão X.Y.Z", lida da configuração do app (`version` do `app.json`), não escrita à mão | Must | Given o hub Perfil rolado até o fim, Then o logo e "Versão 1.0.0" aparecem; com a versão mudada no `app.json`, o texto acompanha; o leitor de tela anuncia "Reelix, versão 1.0.0" |
| R13 | Contraste e cor: o símbolo usa a versão em cor (gradiente) a partir de 48 px e a de uma cor abaixo disso (regra da `0026`). O símbolo não é texto, então ≥ 3:1 sobre `background` basta | Must | Given o símbolo no cabeçalho (abaixo de 48 px), Then usa a versão de uma cor; `tokens:check` sem par novo falhando |
| R14 | Documentação atualizada: `DESIGN.md` §5, §6 (exceção à regra "nada acima do título": o símbolo fica **ao lado**) e §7 (o pulso do logo entra na lista de movimentos), `DESIGN_SYSTEM.md` e `assets/brand/README.md` (uso de cada peça) | Must | Given os docs, Then descrevem onde a marca aparece e o contrato dos componentes; `ui/splash-screen.svg` segue listado como reserva se não for usado |
| R15 | Capturas das telas afetadas recapturadas a 375 e 768 px: 5 abas, carregamento, erro de inicialização, não encontrada, um vazio ilustrado e o Perfil com rodapé | Must | `npm run design:capture` gera as capturas e `npm run design:audit` passa |
| R16 | Uma passagem suave do splash para o carregamento (fade curto com `motion.duration`), sem animação quando "reduzir movimento" está ligado | Could | Given abertura a frio, Then a troca é um fade ≤ `motion.duration.entrance` |

## 5. Fluxos e estados

- **Caminho feliz (abertura):** a pessoa toca no ícone e vê o splash nativo (logo vertical). A fonte carrega, o app desenha o carregamento de tela cheia com o mesmo logo, agora pulsando, e "Carregando sua sessão" e o splash é escondido. Com sessão, vem "Carregando sua conta" (mesmo visual) e depois o Início, com o símbolo ao lado de "Séries". Sem sessão, vem a entrada, que já tem o logo.
- **Navegação:** em cada aba, o símbolo aparece ao lado do título. Ao abrir uma tela empilhada, o cabeçalho volta ao padrão sem símbolo. No hub Perfil, o rodapé com logo e versão fica no fim da rolagem.
- **Vazio:** `EmptyState` ilustrado mostra o símbolo, o título e o convite, como hoje. A página não encontrada segue o mesmo padrão.
- **Carregando:** tela cheia com logo pulsando e texto. Carregamentos de seção continuam com spinner ou skeleton.
- **Erro:** a inicialização mostra símbolo, "Não foi possível iniciar o Reelix", a mensagem e "Tentar novamente". Na falha de fonte, o splash é escondido e aparecem o símbolo e a mensagem. Como a fonte do sistema é usada nessa tela, o texto não depende da Plus Jakarta Sans.
- **Sucesso parcial:** não se aplica. Cada peça da marca é um asset local, sem rede. Se um SVG não renderizar, a tela continua funcional porque o texto não depende da imagem.
- **Cancelamento/retry:** "Tentar novamente" no erro de inicialização volta ao carregamento de tela cheia com o logo.

## 6. Acceptance Criteria

- [ ] Given cada uma das 5 abas, When abre, Then o símbolo aparece ao lado do título e o leitor de tela anuncia só o título.
- [ ] Given uma tela empilhada, Then o cabeçalho não tem símbolo.
- [ ] Given abertura a frio no Android, Then o splash passa para o carregamento com o mesmo logo, sem spinner genérico nem salto de posição.
- [ ] Given "reduzir movimento" ligado, Then o logo do carregamento fica parado.
- [ ] Given falha ao carregar a fonte, Then o splash é escondido e o erro aparece com o símbolo.
- [ ] Given erro de inicialização, Then o símbolo aparece acima do título e "Tentar novamente" funciona.
- [ ] Given a página não encontrada e um vazio ilustrado, Then o símbolo aparece no lugar da ilustração antiga.
- [ ] Given o fim do hub Perfil, Then aparecem o logo e "Versão 1.0.0", lida do `app.json`.
- [ ] Given `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run tokens:check`, `npm run design:audit` (em `mobile/`) e `npm run test:e2e` (em `e2e/`), Then passam.

## 7. O que fazer

1. Componente de marca (símbolo e logo, decorativo ou rotulado) e tokens de tamanho que faltarem (ex.: símbolo do cabeçalho e logo do carregamento igual ao `imageWidth` do splash).
2. `ScreenHeader` com opção de marca, ligada nas 5 abas.
3. `LoadingState fullscreen` com logo e pulso (reaproveitando o padrão de animação do `Skeleton` e `useReducedMotion`).
4. Splash: segurar até a fonte resolver e esconder quando a primeira tela desenhar, nos dois caminhos (sucesso e erro).
5. Erros de tela cheia em `_layout.tsx` com o símbolo.
6. `EmptyState` ilustrado com o símbolo.
7. Rodapé do hub Perfil com logo e versão.
8. Testes Jest (cabeçalho, carregamento, reduzir movimento, splash em sucesso e erro, rodapé) e ajuste dos E2E/axe afetados.
9. Recapturas e documentação (R14, R15). ADR curto se o "símbolo ao lado do título" for tratado como mudança da decisão de cabeçalho da `0020`.

## 8. O que não fazer

- Não redesenhar, recolorir, esticar nem recriar o logo com texto estilizado. Use as peças do kit nas variantes certas (`DESIGN.md` §5).
- Não pôr nada **acima** do título nas abas. O símbolo fica ao lado e o título continua o único `header`.
- Não anunciar "Reelix" a cada tela no leitor de tela.
- Não usar gradiente nem vermelho como preenchimento decorativo de tela.
- Não deixar o app preso no splash em nenhum caminho de erro.
- Não animar o logo de forma contínua e chamativa: só o pulso de opacidade, com tokens e respeitando "reduzir movimento".
- Não trocar o spinner de carregamentos inline nem de botões.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Dependência | `expo-splash-screen` (já instalado, `~58.0.13`) e `expo-constants` (já instalado) | Sem dependência nova |
| Dependência | Kit de marca da `0026` (`symbol`, `logo-vertical`, `logo-white`, versões de uma cor) | Usar as peças existentes; se faltar a variante de uma cor do símbolo em SVG, gerá-la pelo `brand:generate` a partir do mesmo desenho |
| Risco       | O símbolo no cabeçalho tira espaço de títulos longos e de ações em 375 px com fonte grande | R4: medir com "Minha Lista" e fonte máxima; símbolo pequeno de token |
| Risco       | Splash preso se `hideAsync` não for chamado num caminho de erro | R9 com teste Jest dos dois caminhos |
| Risco       | O tamanho do splash no Android 12+ é controlado pelo sistema (ícone recortado), então o "mesmo tamanho" pode não bater | Medir no aparelho; se não bater, registrar a diferença e preferir o fade da R16 a um salto |
| Risco       | Testes e E2E que buscam o spinner de tela cheia ou a ilustração antiga quebram | Atualizar seletores por papel/rótulo, não por imagem |
| Risco       | A regra da `0020` ("nada acima do título") é lida como proibição de qualquer marca no cabeçalho | R14: registrar a exceção no `DESIGN.md` |

## 10. Resultado

Como validar que a spec foi atendida:

- **Comando/verificação:** em `mobile/`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run tokens:check`, `npm run design:capture` e `npm run design:audit`; em `e2e/`, `npm run test:e2e`; abertura a frio no APK de desenvolvimento.
- **Evidência esperada:** capturas novas (R15), gates verdes e vídeo ou sequência de capturas da abertura a frio sem spinner genérico.
- **Comportamento observável:** o nome e o símbolo do Reelix aparecem em todas as abas, em toda espera e erro de tela cheia, nos vazios e no Perfil. A abertura vai do splash ao app sem trocar de imagem.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Decisão (2026-12-01): símbolo em **todas** as abas, ao lado do título | R2 a R4 | — | Usuário |
| Decisão (2026-12-01): carregamento de tela cheia com logo vertical e pulso | R5, R6, R8 | — | Usuário |
| Decisão (2026-12-01): marca também no erro de tela cheia, na página não encontrada, nos estados vazios e no rodapé do Perfil com versão | R10 a R12 | — | Usuário |
| Premissa: nos vazios, o símbolo **substitui** `ui/empty-state.svg`, que vira reserva do kit. A alternativa é mostrar o símbolo junto da ilustração atual | R11 | Não | Usuário (na revisão das capturas) |
| Premissa: o símbolo no cabeçalho é decorativo para o leitor de tela; o nome aparece rotulado no rodapé do Perfil, na entrada e no `<title>` do web | R1, R3 | Não | Usuário |
| Premissa: na Início, o símbolo fica ao lado de "Séries"/"Filmes", como nas outras abas, e não há logo horizontal no topo | R2 | Não | Usuário |
| Premissa: a versão exibida é a `version` do `app.json` (hoje 1.0.0), sem número de build | R12 | Não | Usuário |
| Premissa: o slogan em inglês do `logo-white` continua no rodapé do Perfil, como em toda peça do kit (`0026`) | R12 | Não | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-12-01 | Criação | Usuário apontou que o nome e o logo não aparecem durante a navegação e escolheu onde aplicar a marca (abas, carregamento com pulso, erro, não encontrada, vazios, rodapé do Perfil) |
