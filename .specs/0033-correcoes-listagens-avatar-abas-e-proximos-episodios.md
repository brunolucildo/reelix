# 0033 — Correções de listagens, avatar de amigos, abas de Minha Lista e Próximos episódios

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** rascunho
- **Slug:** correcoes-listagens-avatar-abas-e-proximos-episodios
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30
- **Owner:** Usuário
- **Relacionados:** spec `0019` (design tokens e primitivos — `Carousel`, `Pagination`, `SegmentedControl`), spec `0020` (refatoração visual das telas), spec `0030` (bloqueio — tela de pessoas bloqueadas)

## 1. Escopo

### Dentro do escopo

- **A. Listagens sem paginação.** Conquistas › "Atividade recente" ganha paginação; e toda listagem do app que cresce com os dados do usuário e hoje é desenhada inteira (ou cortada sem aviso) passa a ter paginação, "carregar mais" ou carrossel horizontal. Inventário na §2.
- **B. Avatar na lista de amigos.** "Seus amigos", "Solicitações" (recebidas e enviadas) e a busca de pessoas mostram o avatar escolhido pela outra pessoa, não só a inicial.
- **C. Abas de Minha Lista.** Ao tocar numa aba de um `SegmentedControl` rolável (Acompanhando, Quero assistir, Favoritos, Listas), o carrossel rola até deixar a aba selecionada inteira visível.
- **D. Próximos episódios na Home.** A seção vira carrossel horizontal no padrão das outras seções da Home, com a imagem do episódio e quantos dias faltam para ele sair.

### Fora do escopo

- Lista de conquistas (medalhas) da tela Conquistas: é um catálogo fixo e pequeno definido pelo backend, não cresce com o uso.
- Busca de pessoas (`/api/v1/social/users?limit=20`): é limitada por design; a pessoa refina o termo. Só entra o avatar (item B).
- Episódios dentro de uma temporada (`series-seasons-section`): a quantidade é limitada pela própria temporada.
- Mudar o desenho do `Pagination`, do `Carousel` ou de qualquer primitivo além do comportamento de rolagem descrito em C.
- Upload de foto de avatar (hoje o avatar é uma das ilustrações pré-definidas, `avatarKey`).
- Notificações push ou lembretes de episódio.

## 2. Contexto

Estado atual, verificado no código:

**A — Listagens.** `useGamificationScreen` busca `useTrackingHistory(1, 20)` (`mobile/src/features/gamification/hooks/use-gamification-screen.ts:32`) e `ActivityHistorySection` desenha os 20 itens em coluna, agrupados por mês, sem paginação. Ou seja: não passa de 20 (o 21º em diante nunca aparece) e os 20 ocupam a tela inteira. Se o limite fosse aumentado, o problema de rolagem descrito pelo usuário apareceria. Inventário das demais listagens:

| Tela / seção | Situação hoje | Ação nesta spec |
| --- | --- | --- |
| Conquistas › Atividade recente | Fixa em 20, vertical, sem paginação | **Corrigir (R1)** |
| Configurações › Pessoas bloqueadas (`app/blocked-people.tsx`) | `GET` devolve a lista inteira; tudo desenhado em coluna | **Corrigir (R2)** |
| Home › Próximos episódios (`use-upcoming-calendar.ts`) | Considera só as 12 primeiras séries acompanhadas (`useTrackedSeries(1, 12)`); episódios em coluna | **Corrigir (R7–R10)** |
| Home › Continuar assistindo | Carrossel com 8 + "Ver tudo" para `/tracking` | Já ok |
| Minha Lista (Favoritos, Quero assistir, Listas) | `Pagination` | Já ok |
| Registro (`/tracking`): histórico e séries | `Pagination` | Já ok |
| Minhas avaliações | `Pagination` | Já ok |
| Social: feed, amigos, solicitações | Infinite query + "Mais …" | Já ok |
| Perfil social: atividades, favoritos | Infinite query / "ver mais" | Já ok |
| Notificações | Infinite query + "Carregar mais" | Já ok |
| Ranking entre amigos | Cursor + "Mais" | Já ok |
| Comentários de avaliação | Infinite query + "Mais" | Já ok |

**B — Avatar.** O avatar do usuário é uma ilustração escolhida (`UserProfile.AvatarKey`) e o `UserAvatar` desenha a ilustração quando recebe `avatarKey`. Mas `FriendItemResponse`, `FriendRequestResponse` e `SocialUserResponse` (`backend/Reelix.Api/Social/Contracts/SocialResponses.cs`) não trazem `AvatarKey`, e as telas passam só `uri={friend.avatarUrl}` — campo que a API nunca preenche. Resultado: sempre a inicial. O feed (`actorAvatarKey`) e o perfil (`avatarKey`) já funcionam.

**C — Abas.** `SegmentedControl` com `scrollable` (`mobile/src/components/ui/segmented-control.tsx`) é um `ScrollView` horizontal que não reage à troca de `value`: ao tocar na borda visível de "Listas", a aba fica selecionada mas meio cortada, e o carrossel continua mostrando a anterior.

**D — Próximos episódios.** `UpcomingCalendarSection` desenha uma linha de texto por episódio (data, série, código). As outras seções da Home usam `Carousel` com cartões de imagem. O dado da temporada já tem `stillUrl` por episódio (`catalog-api.ts:52`), e o título da série (pôster/backdrop) já é carregado em `titleBySeries`.

## 3. Necessidade de negócio

| Item | Descrição |
| --- | --- |
| Usuário/papel afetado | Qualquer pessoa autenticada usando o app mobile |
| Decisão ou ação que muda | Conseguir ver toda a atividade sem rolar uma tela infinita; reconhecer amigos pelo avatar; navegar entre as abas de Minha Lista sem aba cortada; ver de relance o que estreia e quando |
| Resultado esperado | Telas com tamanho previsível, identidade visual dos amigos coerente com o feed e o perfil, Home consistente |
| Métrica de sucesso | Nenhuma listagem do inventário desenha mais de uma página de itens de uma vez; 100% das linhas de amigos/solicitações/busca com avatar quando a pessoa escolheu um |

## 4. Requisitos

| ID | Requisito | Prioridade | Critério de aceite |
| --- | --- | --- | --- |
| R1 | "Atividade recente" em Conquistas mostra 10 itens por página com o `Pagination` do app, mantendo o agrupamento por mês dentro da página e a ordem do mais recente para o mais antigo | Must | Given 25 itens no histórico, When abro Conquistas, Then vejo 10 itens e o paginador indica 3 páginas; When vou para a página 3, Then vejo 5 itens |
| R2 | Pessoas bloqueadas não desenham mais de 20 pessoas de uma vez: paginação (`Pagination` ou "Mais pessoas") | Must | Given 30 pessoas bloqueadas, When abro a tela, Then vejo 20 e um controle para ver as outras 10 |
| R3 | O contrato de amigos, solicitações (recebidas/enviadas) e busca de pessoas inclui `avatarKey` (nulo quando a pessoa usa iniciais), respeitando bloqueio e visibilidade já existentes | Must | Given o amigo escolheu o avatar "robot", When `GET` da lista de amigos, Then o item tem `avatarKey: "robot"` |
| R4 | As linhas de "Seus amigos", "Solicitações" e "Buscar pessoas" passam `avatarKey` ao `UserAvatar`; sem avatar, mostram a inicial como hoje | Must | Given um amigo com avatar e outro sem, When abro Social › Amigos, Then o primeiro mostra a ilustração e o segundo a inicial |
| R5 | `SegmentedControl` rolável rola até a opção selecionada ficar inteira visível sempre que `value` muda (toque ou mudança externa, ex.: deep link), com animação respeitando "reduzir movimento" | Must | Given estou em "Acompanhando" e "Listas" está meio cortada, When toco em "Listas", Then o carrossel rola e "Listas" fica inteira visível e selecionada |
| R6 | Ao abrir uma tela com aba inicial fora da área visível, o carrossel já começa posicionado nela | Should | Given abro Minha Lista com `section=lists`, Then "Listas" aparece inteira sem eu rolar |
| R7 | "Próximos episódios" vira `Carousel` horizontal; cada cartão tem a imagem do episódio (`stillUrl`), com fallback para o backdrop/pôster da série e depois para o fallback padrão do `Poster` | Must | Given um episódio com `stillUrl`, Then o cartão mostra o still; Given sem `stillUrl`, Then mostra a imagem da série |
| R8 | Cada cartão mostra nome da série, código (`T1E5`), selo de Estreia/Final quando aplicável e quanto falta: "Hoje", "Amanhã" ou "Em N dias" (dias de calendário no fuso do aparelho) | Must | Given hoje é 30/11 e o episódio sai em 03/12, Then o cartão diz "Em 3 dias"; Given sai hoje, Then diz "Hoje" |
| R9 | Os filtros Todos/Estreias/Finais, os estados vazio/erro/carregando e a navegação ao tocar (para a série) continuam funcionando; o carregando usa o skeleton `stills` | Must | Given filtro "Estreias" sem estreias, Then aparece o vazio "Nenhum episódio neste filtro" |
| R10 | Próximos episódios deixa de ignorar as séries acompanhadas além da 12ª | Should | Given 15 séries acompanhadas com episódio futuro, Then os episódios das 15 aparecem no carrossel |
| R11 | O rótulo de acessibilidade de cada cartão de Próximos episódios inclui série, código, quanto falta e a data | Must | Leitor de tela anuncia, por ex., "Severance, T2E5, em 3 dias, quarta 3 de dezembro" |

## 5. Fluxos e estados

- **Caminho feliz:** abrir Conquistas → ver a página 1 da atividade e trocar de página; abrir Social › Amigos → ver avatares; tocar numa aba cortada de Minha Lista → o carrossel rola até ela; abrir a Home → rolar horizontalmente os próximos episódios e tocar num deles para abrir a série.
- **Vazio:** mantêm os textos atuais ("Nada registrado ainda", "Nenhum episódio com data marcada", "Nenhum episódio neste filtro", vazio de bloqueados).
- **Carregando:** Atividade recente e bloqueados com skeleton `rows` ao trocar de página (mantendo a página anterior visível enquanto carrega, como em Minha Lista); Próximos episódios com skeleton `stills`.
- **Erro:** mensagens e "Tentar de novo" atuais. Avatar que não for reconhecido (chave desconhecida) cai na inicial, sem erro.
- **Sucesso parcial:** em Próximos episódios, uma série cuja temporada falhou não impede as outras de aparecerem (comportamento atual mantido); imagem que falha usa o fallback do `Poster`.
- **Cancelamento/retry:** trocar de página cancela a requisição anterior (signal do React Query).

## 6. Acceptance Criteria

- [ ] Given 25 atividades, When abro Conquistas, Then vejo 10 e um paginador de 3 páginas; a tela não fica mais longa que uma página de itens.
- [ ] Given 30 pessoas bloqueadas, When abro a tela, Then vejo no máximo 20 de uma vez e consigo chegar às outras.
- [ ] Given um amigo com avatar escolhido, When vejo Seus amigos, Solicitações ou Buscar pessoas, Then aparece a ilustração dele.
- [ ] Given um amigo sem avatar, Then aparece a inicial.
- [ ] Given estou na aba "Acompanhando", When toco na ponta visível de "Listas", Then o carrossel rola e "Listas" fica inteira visível e selecionada.
- [ ] Given o mesmo vale para outros `SegmentedControl` roláveis do app, Then nenhum deles deixa a aba selecionada cortada.
- [ ] Given episódios futuros de séries acompanhadas, When abro a Home, Then "Próximos episódios" é um carrossel horizontal com imagem, série, código e "Hoje"/"Amanhã"/"Em N dias".
- [ ] Given filtro Estreias/Finais, Then o carrossel mostra só os episódios do filtro.
- [ ] Testes automatizados (Jest/RNTL) cobrem: paginação da atividade, `avatarKey` nas linhas sociais, cálculo de dias, e o contrato do backend (xUnit) com `AvatarKey`.

## 7. O que fazer

1. **Backend:** incluir `AvatarKey` (nullable) nos modelos `SocialUser`, `FriendRequest`, `FriendItem` e nas respostas `SocialUserResponse`, `FriendRequestResponse`, `FriendItemResponse`, lendo de `UserProfile.AvatarKey` na mesma consulta (sem N+1). Avaliar paginação de `GET` de pessoas bloqueadas (ver pergunta P2).
2. **Mobile — contrato:** adicionar `avatarKey` aos schemas Zod de `social-api.ts` e passar `avatarKey` ao `UserAvatar` em `friends-section`, `requests-section` e `discover-section`.
3. **Mobile — atividade recente:** paginar `ActivityHistorySection` com `useTrackingHistory(page, 10)` e `Pagination`, agrupando por mês dentro da página.
4. **Mobile — bloqueados:** paginar a lista conforme decisão de P2.
5. **Mobile — `SegmentedControl`:** guardar o layout (x/largura) de cada opção e, quando `value` mudar, rolar o `ScrollView` para deixá-la inteira visível (`scrollTo`, `animated` desligado com "reduzir movimento").
6. **Mobile — Próximos episódios:** trocar a coluna por `Carousel` com um cartão de still (`Poster size="still"`), adicionar formatador de "dias até" em `lib/format.ts` (com teste), expor `stillUrl` e a imagem da série em `CalendarEpisode`, e remover o teto de 12 séries.
7. Atualizar `.docs/` se algum padrão de listagem ou de componente mudar (ex.: regra "listagem que cresce com dados do usuário tem paginação ou carrossel" em `DESIGN_SYSTEM.md`).

## 8. O que não fazer

- Não aumentar o limite fixo de 20 da atividade como "correção".
- Não buscar o perfil de cada amigo individualmente para descobrir o avatar (N+1); o dado vem na lista.
- Não usar `avatarUrl` como fonte do avatar; manter o campo opcional só por compatibilidade.
- Não criar um novo componente de abas; corrigir o `SegmentedControl` existente.
- Não buscar dados novos do TMDB fora do que o catálogo já devolve para o card de episódio.

## 9. Riscos e dependências

| Tipo | Descrição | Mitigação |
| --- | --- | --- |
| Dependência | Itens B e A(bloqueados) exigem deploy do backend antes do app | Campos novos são aditivos e opcionais no Zod; app antigo continua funcionando |
| Risco | Muitos episódios futuros sem `stillUrl` (TMDB raramente tem still antes da estreia) | Fallback para a imagem da série (R7) |
| Risco | Remover o teto de 12 séries multiplica requisições de temporadas na Home | Paginar as séries acompanhadas em lotes ou limitar a janela de datas (ver P3); `staleTime.catalog` já reduz repetição |
| Risco | Fuso do aparelho vs. data de lançamento sem hora | Comparar só datas locais (`localDateKey`), como já é feito |

## 10. Resultado

- **Comando/verificação:** `dotnet test` na solução; `npm run lint`, `npx tsc --noEmit` e `npm test` em `mobile/`.
- **Evidência esperada:** testes novos verdes; contrato de `/api/v1/social/friends` com `avatarKey`.
- **Comportamento observável:** os quatro fluxos da §5 no aparelho ou no Expo Web.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| --- | --- | --- | --- |
| P1 — Premissa: Atividade recente usa paginação numerada (`Pagination`, 10 por página), igual a Minha Lista, e não carrossel horizontal, porque os itens são agrupados por mês | Layout da seção | Não | Usuário |
| P2 — Pessoas bloqueadas: paginar no backend (cursor/página) ou no cliente? Premissa: no backend, `page`/`pageSize=20`, padrão das listas | Contrato da API | Não | Usuário |
| P3 — Próximos episódios sem o teto de 12 séries: limitar a janela (ex.: próximos 60 dias) e mostrar no máximo N cartões + "Ver tudo"? Premissa: sem teto de séries, janela de 60 dias, carrossel com todos os episódios da janela | Custo de requisições | Não | Usuário |
| P4 — Premissa: a correção de rolagem vale para todo `SegmentedControl` rolável, não só Minha Lista | Escopo do componente | Não | Usuário |
| P5 — Premissa: "dias que faltam" conta dias de calendário (amanhã = 1, mesmo faltando poucas horas) | Texto do cartão | Não | Usuário |

## 12. Refinamento

| Data | O que mudou | Motivo |
| --- | --- | --- |
| 2026-11-30 | Criação | Pedido de correções no app após uso |
