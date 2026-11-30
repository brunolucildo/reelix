# 0033 — Correções de listagens, avatar de amigos, abas de Minha Lista e Próximos episódios

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** concluída (2026-11-30; QA manual no aparelho pendente)
- **Slug:** correcoes-listagens-avatar-abas-e-proximos-episodios
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30 (refine-spec)
- **Owner:** Usuário
- **Relacionados:** plano `.plans/correcoes-listagens-avatar-abas-e-proximos-episodios-plan.md`, spec `0019` (design tokens e primitivos — `Carousel`, `Pagination`, `SegmentedControl`), spec `0020` (refatoração visual das telas), spec `0030` (bloqueio — tela de pessoas bloqueadas)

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
| Configurações › Pessoas bloqueadas (`app/blocked-people.tsx`) | `GetBlockedPeopleUseCase` lê a lista inteira (`IBlockStore.ListByBlockerAsync`) e o app desenha tudo em coluna | **Corrigir (R2)** |
| Home › Próximos episódios (`use-upcoming-calendar.ts`) | Considera só as 12 primeiras séries acompanhadas (`useTrackedSeries(1, 12)`); episódios em coluna | **Corrigir (R7–R10)** |
| Home › Continuar assistindo | Carrossel com 8 + "Ver tudo" para `/tracking` | Já ok |
| Minha Lista (Favoritos, Quero assistir, Listas) | `Pagination` | Já ok |
| Registro (`/tracking`): histórico e séries | `Pagination` | Já ok |
| Minhas avaliações | `Pagination` | Já ok |
| Social: feed, amigos, solicitações | Infinite query + "Mais …" | Já ok |
| Perfil social: atividades, favoritos | Infinite query; favoritos de 12 em 12 com "Mais favoritos" | Já ok |
| Notificações | Infinite query + "Carregar mais" | Já ok |
| Ranking entre amigos | Cursor + "Mais" | Já ok |
| Comentários de avaliação | Infinite query + "Mais" | Já ok |

**B — Avatar.** O avatar do usuário é uma ilustração escolhida (`UserProfile.AvatarKey`) e o `UserAvatar` desenha a ilustração quando recebe `avatarKey`. Mas `FriendItemResponse`, `FriendRequestResponse` e `SocialUserResponse` (`backend/Reelix.Api/Social/Contracts/SocialResponses.cs`) não trazem `AvatarKey`, e as telas passam só `uri={friend.avatarUrl}` — campo que a API nunca preenche. Resultado: sempre a inicial. O feed (`actorAvatarKey`) e o perfil (`avatarKey`) já funcionam. Os use cases de amigos e solicitações já carregam `ProfileCard` (que tem `AvatarKey`) via `IUserProfileDirectory.GetCardsAsync`, e a busca usa `SearchDiscoverableAsync`, que também devolve `ProfileCard`: falta só mapear o campo até a resposta.

**C — Abas.** `SegmentedControl` com `scrollable` (`mobile/src/components/ui/segmented-control.tsx`) é um `ScrollView` horizontal que não reage à troca de `value`. Hoje só dois lugares usam `scrollable`: Minha Lista (`app/(tabs)/lists.tsx`) e as abas de temporada da série (`features/catalog/components/season-tabs.tsx`). Em Minha Lista, ao tocar na borda visível de "Listas", a aba fica selecionada mas meio cortada, e o carrossel continua mostrando a anterior.

**D — Próximos episódios.** `UpcomingCalendarSection` desenha uma linha de texto por episódio (data, série, código). As outras seções da Home usam `Carousel` com cartões de imagem. O dado da temporada já tem `stillUrl` por episódio (`catalog-api.ts:52`), e o título da série (pôster/backdrop) já é carregado em `titleBySeries`.

## 3. Necessidade de negócio

| Item | Descrição |
| --- | --- |
| Usuário/papel afetado | Qualquer pessoa autenticada usando o app mobile |
| Decisão ou ação que muda | Conseguir ver toda a atividade sem rolar uma tela infinita; reconhecer amigos pelo avatar; navegar entre as abas de Minha Lista sem aba cortada; ver de relance o que estreia e quando |
| Resultado esperado | Telas com tamanho previsível, identidade visual dos amigos coerente com o feed e o perfil, Home consistente |
| Métrica de sucesso | Nenhuma listagem marcada "Corrigir" na §2 desenha mais de uma página (10 na atividade, 20 nos bloqueados) de uma vez; as respostas de amigos, solicitações e busca trazem `avatarKey` e as três telas o repassam ao `UserAvatar` (coberto por teste) |

## 4. Requisitos

| ID | Requisito | Prioridade | Critério de aceite |
| --- | --- | --- | --- |
| R1 | "Atividade recente" em Conquistas mostra 10 itens por página com o `Pagination` do app (anterior/próxima), mantendo o agrupamento por mês dentro da página e a ordem do mais recente para o mais antigo; com até 10 itens o paginador não aparece (comportamento atual do `Pagination`) | Must | Given 25 itens no histórico, When abro Conquistas, Then vejo 10 itens e o paginador indica página 1 de 3; When avanço até a página 3, Then vejo 5 itens; Given 7 itens, Then vejo os 7 e nenhum paginador |
| R2 | Pessoas bloqueadas mostram 20 por página com o `Pagination` do app, da mais recente para a mais antiga (ordem atual); ao desbloquear a última pessoa de uma página que não é a primeira, a tela volta para a página anterior | Must | Given 30 pessoas bloqueadas, When abro a tela, Then vejo 20 e o paginador indica página 1 de 2; When avanço, Then vejo as outras 10 |
| R3 | O contrato de amigos, solicitações (recebidas/enviadas) e busca de pessoas inclui `avatarKey` (nulo quando a pessoa usa iniciais), respeitando bloqueio e visibilidade já existentes | Must | Given o amigo escolheu o avatar "robot", When `GET` da lista de amigos, Then o item tem `avatarKey: "robot"` |
| R4 | As linhas de "Seus amigos", "Solicitações" e "Buscar pessoas" passam `avatarKey` ao `UserAvatar`; sem avatar, mostram a inicial como hoje | Must | Given um amigo com avatar e outro sem, When abro Social › Amigos, Then o primeiro mostra a ilustração e o segundo a inicial |
| R5 | `SegmentedControl` rolável rola até a opção selecionada ficar inteira visível sempre que `value` muda (toque ou mudança vinda da tela), com animação desligada quando "reduzir movimento" está ativo (`lib/use-reduced-motion.ts`); opção já inteira visível não provoca rolagem | Must | Given estou em "Acompanhando" e "Listas" está meio cortada, When toco em "Listas", Then o carrossel rola e "Listas" fica inteira visível e selecionada; Given a temporada 8 de uma série está fora da tela nas abas de temporada, When seleciono a temporada 8, Then ela fica inteira visível |
| R6 | Ao abrir uma tela com aba inicial fora da área visível, o carrossel já começa posicionado nela (Minha Lista recebe a aba inicial da rota, `useListsScreen(initialSection)`) | Should | Given abro Minha Lista com a aba inicial "lists", Then "Listas" aparece inteira sem eu rolar |
| R7 | "Próximos episódios" vira `Carousel` horizontal; cada cartão tem a imagem do episódio (`stillUrl`), com fallback para o backdrop/pôster da série e depois para o fallback padrão do `Poster` | Must | Given um episódio com `stillUrl`, Then o cartão mostra o still; Given sem `stillUrl`, Then mostra a imagem da série |
| R8 | Cada cartão mostra nome da série, código (`T1E5`), selo de Estreia/Final quando aplicável e quanto falta: "Hoje", "Amanhã" ou "Em N dias" (dias de calendário no fuso do aparelho) | Must | Given hoje é 30/11 e o episódio sai em 03/12, Then o cartão diz "Em 3 dias"; Given sai hoje, Then diz "Hoje" |
| R9 | Os filtros Todos/Estreias/Finais, os estados vazio/erro/carregando e a navegação ao tocar (para a série) continuam funcionando; o carregando usa o skeleton `stills` | Must | Given filtro "Estreias" sem estreias, Then aparece o vazio "Nenhum episódio neste filtro" |
| R10 | Próximos episódios deixa de ignorar as séries acompanhadas além da 12ª: considera até 100 séries, o mesmo teto de "Comece a assistir" (`useTrackedSeries(1, 100)` em `use-start-watching.ts`), sem janela de datas | Should | Given 15 séries acompanhadas com episódio futuro, Then os episódios das 15 aparecem no carrossel |
| R11 | O rótulo de acessibilidade de cada cartão de Próximos episódios inclui série, código, quanto falta e a data | Must | Given um episódio que sai em 3 dias, Then o rótulo contém o nome da série, o código, "em 3 dias" e a data no formato de `formatWeekdayShort` + `formatDayMonthShort` |

## 5. Fluxos e estados

- **Caminho feliz:** abrir Conquistas → ver a página 1 da atividade e trocar de página; abrir Social › Amigos → ver avatares; tocar numa aba cortada de Minha Lista → o carrossel rola até ela; abrir a Home → rolar horizontalmente os próximos episódios e tocar num deles para abrir a série.
- **Vazio:** mantêm os textos atuais ("Nada registrado ainda", "Nenhum episódio com data marcada", "Nenhum episódio neste filtro", vazio de bloqueados).
- **Carregando:** Atividade recente e bloqueados mostram skeleton `rows` ao carregar uma página e o `Pagination` com `isFetching` (setas desabilitadas), como as listas paginadas atuais; Próximos episódios com skeleton `stills`.
- **Erro:** mensagens e "Tentar de novo" atuais. Avatar que não for reconhecido (chave desconhecida) cai na inicial, sem erro.
- **Sucesso parcial:** em Próximos episódios, uma série cuja temporada falhou não impede as outras de aparecerem (comportamento atual mantido); imagem que falha usa o fallback do `Poster`.
- **Cancelamento/retry:** trocar de página cancela a requisição anterior (signal do React Query).

## 6. Acceptance Criteria

- [ ] Given 25 atividades, When abro Conquistas, Then vejo 10 e um paginador de 3 páginas; a tela não fica mais longa que uma página de itens.
- [ ] Given 30 pessoas bloqueadas, When abro a tela, Then vejo no máximo 20 de uma vez e consigo chegar às outras.
- [ ] Given um amigo com avatar escolhido, When vejo Seus amigos, Solicitações ou Buscar pessoas, Then aparece a ilustração dele.
- [ ] Given um amigo sem avatar, Then aparece a inicial.
- [ ] Given estou na aba "Acompanhando", When toco na ponta visível de "Listas", Then o carrossel rola e "Listas" fica inteira visível e selecionada.
- [ ] Given as abas de temporada de uma série com muitas temporadas, When seleciono uma temporada fora da tela, Then ela fica inteira visível.
- [ ] Given episódios futuros de séries acompanhadas, When abro a Home, Then "Próximos episódios" é um carrossel horizontal com imagem, série, código e "Hoje"/"Amanhã"/"Em N dias".
- [ ] Given filtro Estreias/Finais, Then o carrossel mostra só os episódios do filtro.
- [ ] Testes automatizados (Jest/RNTL) cobrem: paginação da atividade, `avatarKey` nas linhas sociais, cálculo de dias, e o contrato do backend (xUnit) com `AvatarKey`.

## 7. O que fazer

1. **Backend:** incluir `AvatarKey` (nullable) nos modelos `SocialUser`, `FriendRequest`, `FriendItem` e nas respostas `SocialUserResponse`, `FriendRequestResponse`, `FriendItemResponse`, mapeando do `ProfileCard` que os use cases já carregam (sem consulta nova). Paginar o `GET` de pessoas bloqueadas com `page`/`pageSize` e `totalCount`, como as listas de tracking (ver P2).
2. **Mobile — contrato:** adicionar `avatarKey` aos schemas Zod de `social-api.ts` e passar `avatarKey` ao `UserAvatar` em `friends-section`, `requests-section` e `discover-section`.
3. **Mobile — atividade recente:** paginar `ActivityHistorySection` com `useTrackingHistory(page, 10)` e `Pagination`, agrupando por mês dentro da página.
4. **Mobile — bloqueados:** paginar a tela com `Pagination`, 20 por página.
5. **Mobile — `SegmentedControl`:** guardar o layout (x/largura) de cada opção e, quando `value` mudar, rolar o `ScrollView` para deixá-la inteira visível (`scrollTo`, `animated` desligado com "reduzir movimento").
6. **Mobile — Próximos episódios:** trocar a coluna por `Carousel` com um cartão de still (`Poster size="still"`), adicionar formatador de "dias até" em `lib/format.ts` (com teste), expor `stillUrl` e a imagem da série em `CalendarEpisode`, e trocar o teto de 12 séries por 100 (R10).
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
| Risco | Subir o teto de 12 para 100 séries multiplica requisições de temporadas na Home | `staleTime.catalog` já reduz repetição; se medir lentidão, decidir P3 (janela de datas) antes de liberar |
| Risco | Paginar bloqueados muda o contrato de `GET` de pessoas bloqueadas (hoje um array) | Mudar app e API juntos; o app atual quebra com o novo formato, então publicar API e app na mesma janela ou aceitar ambos os formatos no Zod durante a transição |
| Risco | Fuso do aparelho vs. data de lançamento sem hora | Comparar só datas locais (`localDateKey`), como já é feito |

## 10. Resultado

- **Comando/verificação:** `dotnet build Reelix.sln -c Release` e `dotnet test Reelix.sln -c Release` na raiz; `npm run lint`, `npx tsc --noEmit` e `npm test` em `mobile/` (`.docs/DEVELOPMENT.md`).
- **Evidência esperada:** testes novos verdes; contrato de `/api/v1/social/friends` com `avatarKey`.
- **Comportamento observável:** os quatro fluxos da §5 no aparelho ou no Expo Web.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| --- | --- | --- | --- |
| P1 — Premissa: Atividade recente usa paginação numerada (`Pagination`, 10 por página), igual a Minha Lista, e não carrossel horizontal, porque os itens são agrupados por mês | Layout da seção | Não | Usuário |
| P2 — Pessoas bloqueadas: paginar no backend ou no cliente? Premissa: no backend, `page`/`pageSize=20` com `totalCount`, padrão das listas de tracking; a lista de bloqueados tende a ser pequena, então paginar no cliente é a alternativa mais barata se preferir não mudar o contrato | Contrato da API | Não | Usuário |
| P3 — Próximos episódios: limitar a uma janela de datas (ex.: 60 dias) para reduzir requisições? Premissa: sem janela (comportamento atual) e teto de 100 séries (R10); janela só se a Home ficar lenta | Custo de requisições | Não | Usuário |
| P4 — Premissa: a correção de rolagem vale para todo `SegmentedControl` rolável (hoje Minha Lista e abas de temporada), não só Minha Lista | Escopo do componente | Não | Usuário |
| P5 — Premissa: "dias que faltam" conta dias de calendário (amanhã = 1, mesmo faltando poucas horas) | Texto do cartão | Não | Usuário |

## 12. Refinamento

| Data | O que mudou | Motivo |
| --- | --- | --- |
| 2026-11-30 | Criação | Pedido de correções no app após uso |
| 2026-11-30 | refine-spec: removida a afirmação falsa de que Minha Lista mantém a página anterior ao paginar; R1/R2 alinhados ao `Pagination` real (anterior/próxima, some com 1 página); R2 fechado em `Pagination`; R5/AC com os dois usos reais de `scrollable`; R10 com teto concreto (100, como Comece a assistir) e P3 sem janela por padrão; R11 com critério testável; métrica verificável; comandos de `.docs/DEVELOPMENT.md`; risco de contrato de bloqueados; contexto do `ProfileCard` | Auditoria contra o código |
| 2026-11-30 | implement-me: R1–R11 implementados com testes; P1–P5 adotadas como escritas; `GET /blocks` passa a responder `{ items, page, pageSize, totalCount }` | Execução da spec |
