# 0027 — Denúncia, bloqueio mútuo e moderação pela API com a chave do dono

- **Status:** aceito
- **Data:** 2026-11-30
- **Origem:** spec `0030` (`.specs/0030-denuncia-bloqueio-e-moderacao.md`), plano `.plans/0030-denuncia-bloqueio-e-moderacao-plan.md` e REELIX-010; usa as fronteiras do ADR 0018, o ciclo de vida da conta (ADR 0024) e o proxy do ADR 0025

## Contexto

O app tem comentários públicos, perfis públicos e avaliações compartilhadas com amigos, mas ninguém podia denunciar nem bloquear, e o dono não tinha como agir sobre um relato. A Google Play exige essas duas capacidades em apps com conteúdo de usuário. Decisões do usuário em 2026-11-30: alvos comentário, perfil e avaliação; motivos de uma lista fixa; bloqueio que esconde tudo nos dois sentidos; moderação só pela API, com chave de administrador e sem ocultar automático.

## Decisão

1. **Um módulo `Moderation`** é dono das tabelas `reports` e `blocks` (RLS ligada, sem acesso para os papéis da Data API). Os outros módulos nunca leem essas tabelas: consultam `IBlockDirectory` (contas bloqueadas em qualquer direção). Quem é dono do conteúdo implementa as portas que o Moderation define: `IReportTargetReader` (o que o denunciante pode ver e o texto a guardar) e `IReportedContentModerator` (ocultar, descrever o conteúdo atual): Ratings (comentário e avaliação) e Users (perfil).
2. **Bloqueio mútuo e silencioso.** `PUT /blocks/{id}` grava o bloqueio, apaga a relação de amizade (`IFriendshipTerminator`, de Social) e tira da caixa de entrada do bloqueador as notificações causadas pela outra pessoa (`INotificationsAboutAccount`, de Notifications). Comentários (lista), perfil público e de amigo, busca de pessoas, pedido de amizade e conquistas públicas respondem como "não encontrado" nos dois sentidos, igual a um perfil invisível; amigos, atividade, feed e ranking já não a incluem porque a amizade acabou. Desbloquear não restaura a amizade.
3. **Denúncia.** Alvo `comment`, `profile` (id da conta dona) ou `rating` (id da avaliação, visível só na atividade de um amigo que compartilha avaliações). Uma denúncia **aberta** por denunciante e alvo (índice único parcial; repetir devolve a mesma). Conteúdo que o denunciante não vê, que não existe ou que é dele é 404. O denunciado nunca recebe dado de denúncia. A denúncia guarda um **retrato** do conteúdo no momento do envio (até 4.000 caracteres) para o dono revisar mesmo que o autor edite ou apague.
4. **Ocultar.** Comentário → estado `Blocked`, que a edição do autor preserva (já era a regra); avaliação → `hidden_by_moderator`, privada para sempre (o `UPSERT` mantém `private` quando a marca existe); perfil → nome, biografia e avatar voltam ao padrão e deixa de ser público e descobrível, **sem trava** (uma nova edição pode reexibi-lo e uma nova denúncia o oculta de novo; uma trava com ação de liberar fica para quando houver reincidência).
5. **Administração por chave.** `X-Admin-Key` contra `Admin:ApiKey` (SHA-256 dos dois lados e comparação em tempo constante; nunca na query string nem no log). As rotas `/api/v1/admin/reports` só são mapeadas quando a chave está configurada, ficam fora do OpenAPI, não usam sessão de usuário e respondem 401 genérico. Um limite de 20 chamadas por minuto compartilhado por todos (o endereço é forjável atrás do proxy, ADR 0025). A chave não é exigida na partida de produção (só um aviso).
6. **Privacidade e ciclo de vida.** Exportação (`0027`): as denúncias que a conta fez e quantos bloqueios fez, nunca denúncias contra ela nem o retrato do conteúdo alheio. Exclusão: apaga os bloqueios (feitos e recebidos), desvincula as denúncias feitas pela conta (`reporter_account_id` nulo) e apaga o retrato do conteúdo que ela escreveu. Retenção: denúncias fechadas saem 12 meses depois (job diário, `ReportRetentionWorker`).
7. **Abuso.** `reports-write` (10 por hora por conta) e `blocks-write` (5 por minuto); não há ocultar automático.
8. **App.** Folha "Denunciar" com motivos fixos e texto opcional (≤ 300), depois "Bloquear <nome> também"; o `POST /reports` devolve o `ownerAccountId` (nome que o denunciante já vê) para o bloqueio, já que a resposta de comentários não traz a conta do autor. Bloquear e desbloquear invalidam todo o cache de consultas, então as listas abertas se atualizam. `ModalDialog` passou a nomear o diálogo (`aria-label`), o que o axe pedia.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Tabelas de denúncia dentro de Ratings ou Social | Menos código novo | Cada módulo passaria a conhecer três tipos de alvo; bloqueio é transversal | O bloqueio atravessa cinco módulos; um dono próprio mantém as fronteiras |
| Bloqueio de um sentido só (esconde só para quem bloqueou) | Mais simples | A pessoa bloqueada continuaria vendo e enviando pedidos | Decisão do usuário: nos dois sentidos |
| Tela de administração no app, com papéis | Mais cômodo | Produto novo: papéis, telas, permissões | Decisão do usuário: só API |
| Ocultar automático após N denúncias | Reage rápido | Pode ser abusado para silenciar alguém | Decisão do usuário |
| Limite do grupo `/admin` por IP | Isola quem erra | O IP é forjável atrás do proxy | Limite compartilhado |
| Apagar a denúncia ao excluir a conta do denunciante | Mais simples | Perde o relato que o dono pode ainda precisar | Anonimizar e manter até a retenção |

## Consequências

- Cada superfície nova que mostre conteúdo de outra pessoa precisa consultar `IBlockDirectory`; o teste de integração do bloqueio lista as superfícies atuais.
- Operar a moderação exige `Admin__ApiKey` no Railway (`OPERATIONS.md` §8); sem ela as denúncias se acumulam sem ninguém tratá-las. Quem quiser ser avisado de novas denúncias precisa de uma evolução (e-mail ou push).
- A política de privacidade e os termos precisam dizer que denúncias fechadas são mantidas por 12 meses e que backups do Supabase guardam dados excluídos até o fim da retenção.
