# 0029 — App pronto para release Android: callbacks de e-mail, links internos e build de teste

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** rascunho
- **Slug:** app-pronto-para-release-android
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30
- **Owner:** Usuário
- **Relacionados:** REELIX-005; spec `0028` (produção, Supabase, Resend) e `.docs/OPERATIONS.md`; spec `0025` (página não encontrada); spec `0010` (notificações); spec `0009` (social); spec `0027` (conta desativada); ADR 0019 (abas e `Stack.Protected`); `mobile/app.json`, `mobile/eas.json`, `mobile/src/services/auth-redirect.ts`, `mobile/src/app/auth/callback.tsx`, `mobile/src/features/notifications/hooks/use-open-notification.ts`

## 1. Escopo

### Dentro do escopo

- **Callbacks de e-mail (cadastro e recuperação de senha):** fechar o fluxo `reelix://auth/callback` já existente contra o Supabase de produção (URLs de redirecionamento, cadastro confirmado, recuperação de senha, link expirado ou já usado) e validá-lo no aparelho.
- **Links internos por esquema `reelix://`** para: título (filme ou série), perfil de uma pessoa, `/social` e `/notifications`, e **convite de amizade**.
- **Convite de amizade:** a pessoa compartilha um link do próprio perfil (`reelix://social-profile/<accountId>`) pelo menu de compartilhar do sistema; quem abre cai no perfil e usa as regras e ações de amizade que já existem. Sem endpoint novo de backend.
- **Notificação por toque:** o toque numa notificação push passa a abrir também título e perfil (hoje só `/social` e `/notifications`), pelo mesmo caminho dos links.
- **Link com sessão pendente:** quem abre um link sem estar logado entra primeiro e, depois do login, vai ao destino original.
- **Link quebrado:** destino inexistente, id inválido ou conteúdo indisponível mostra a tela `+not-found` (spec `0025`) ou o estado de erro da própria tela, nunca tela em branco.
- **Build de release de teste:** perfil novo no `eas.json` (APK interno, `environment: production`) com `EXPO_PUBLIC_API_URL`, `EXPO_PUBLIC_SUPABASE_URL` e a chave publicável do Supabase **de produção**; checklist de release (nome, versão, ícone, permissões do Android).
- **Docs:** `ARCHITECTURE.md` (REELIX-005), `QA.md`, `OPERATIONS.md` (URLs de redirecionamento do Supabase e variáveis do EAS), ADR se houver decisão estrutural.

### Fora do escopo

- iOS (sem conta Apple; decisão do usuário).
- Links HTTPS verificados (Android App Links) e página web de convite: ficam para quando houver domínio; ver risco R-2 na §9.
- Build `.aab` e publicação na Google Play (decisão: APK interno agora).
- Deep link para comentários, listas, conquistas ou ranking.
- Aceitar ou recusar pedido de amizade **por link** (aceitar continua em `/social`, por notificação ou pela lista de pedidos).
- Criar o ambiente de produção (spec `0028`; passos manuais do usuário) e o push remoto em si (REELIX-006).
- Mudar o desenho das telas ou o copy além das mensagens de erro de link.

## 2. Contexto

O app já define `scheme: "reelix"` e tem `auth-redirect.ts` e `auth/callback.tsx`, validados só no APK de development contra o Supabase de desenvolvimento (login, logout e recuperação de senha). Falta validar o **cadastro por e-mail**, o comportamento com link expirado ou reaproveitado e o retorno em um build de release. Hoje o toque numa notificação só abre `/social` ou `/notifications` (`use-open-notification.ts`), e não há link para título nem perfil. O `eas.json` tem os perfis `development`, `preview` e um `production` vazio, sem variáveis de produção. O ambiente de produção (spec `0028`) será criado pelo usuário: a URL da API e o projeto Supabase de produção ainda não existem.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Pessoa que cria conta ou recupera senha por e-mail, quem recebe notificação e quem recebe um convite de amizade |
| Decisão ou ação que muda | O cadastro termina no app, não num navegador; notificações e convites levam direto ao conteúdo certo |
| Resultado esperado       | Cadastro, recuperação de senha, notificação e convite funcionam num build de release Android contra a produção |
| Métrica de sucesso       | Checklist manual completo no Samsung com o APK de release; 0 links que deixem tela em branco; testes Jest verdes para o roteamento de links |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | O link de confirmação de cadastro abre o app e conclui o cadastro | Must | Given o e-mail de cadastro do Supabase de produção, When a pessoa toca no link no Samsung, Then o app abre, a sessão é criada e ela segue para o onboarding ou a Home; sem sessão fantasma e sem erro |
| R2 | O link de recuperação de senha abre a tela de nova senha; link expirado ou já usado mostra erro claro com caminho de volta | Must | Given link válido, Then abre `auth/reset-password`; Given link expirado ou usado, Then mensagem em pt-BR "Este link expirou ou já foi usado" com ação "Pedir novo link"; teste Jest do callback cobre `code`, `token_hash`, tokens no fragmento, `error` e URL vazia |
| R3 | Todo link `reelix://` interno resolve por uma tabela única de destinos permitidos (título, perfil, `/social`, `/notifications`, convite); o que não estiver na tabela vai para `+not-found` | Must | Given links válidos para cada destino, Then abrem a tela certa; Given `reelix://qualquer/coisa`, `reelix://title/x/y/..` ou um parâmetro malformado, Then `+not-found`; teste Jest da função de resolução (tabela de casos) |
| R4 | Link de título abre a tela do título com `provider`, `contentType` e `externalId` válidos; combinação inválida ou título inexistente mostra o estado de erro da tela | Must | Given `reelix://title/tmdb/movie/603`, Then abre o título; Given `reelix://title/xyz/movie/1`, Then erro/`+not-found` sem crash |
| R5 | Link de perfil e convite de amizade abre `social-profile/<accountId>` respeitando a privacidade: perfil privado, conta desativada ou inexistente mostram "Perfil indisponível", sem revelar qual dos casos é; o próprio perfil abre a aba Perfil | Must | Given o id de uma pessoa com perfil público, Then mostra o perfil e as ações de amizade já existentes; Given perfil privado de não amigo, conta desativada (`0027`) ou id inexistente, Then a mesma mensagem genérica; Given o próprio id, Then Perfil |
| R6 | A pessoa compartilha o próprio convite: ação "Convidar amigos" no Social (ou Perfil) abre o menu de compartilhar do sistema com texto e o link `reelix://social-profile/<meu id>` | Must | Given a ação, When toca, Then o menu abre com a mensagem e o link; o link só contém o id da própria conta (nunca e-mail, nome ou token); web usa a cópia para a área de transferência |
| R7 | Link aberto sem sessão guarda o destino, leva ao login e, após entrar, abre o destino; o destino pendente é descartado ao sair da conta e após uso | Must | Given sem sessão e `reelix://title/tmdb/movie/603`, When faz login, Then abre o título; Given logout depois, Then o destino não persiste; teste Jest do hook |
| R8 | Toque em notificação push abre `/social`, `/notifications`, título ou perfil pelo mesmo resolvedor de R3, com cold start, e continua marcando como lida | Must | Given notificação com `deepLink` de cada tipo, Then abre o destino certo; Given `deepLink` fora da tabela, Then abre `/notifications`; Jest com notificações simuladas |
| R9 | O backend só emite `deepLink` da tabela de destinos permitidos (já valida `/social` e `/notifications`; estender para título e perfil se necessário) | Should | Given `UserNotification` com deep link fora da tabela, Then o domínio rejeita; testes de domínio |
| R10 | Perfil `production` do EAS: APK interno, `environment: production`, variáveis `EXPO_PUBLIC_*` de produção (sem `service_role`, sem segredo); nenhum segredo no repositório | Must | Given `eas.json`, Then o perfil existe e só referencia variáveis públicas do EAS; `gitleaks` do CI verde; `app.json` sem URL de desenvolvimento ou `usesCleartextTraffic` no perfil de produção |
| R11 | O build de release não aceita HTTP em claro nem aponta para a API local | Must | Given o APK de release, Then a API é HTTPS e o plugin de tráfego em claro (`withDevelopmentCleartextTraffic`) só vale em `development` |
| R12 | Checklist de release Android: nome, `versionCode` automático (EAS), ícone novo (spec `0026`), splash, permissões mínimas (`POST_NOTIFICATIONS` só se o push for ativado) | Must | Given o checklist em `QA.md`, Then cada item tem resultado registrado após o build |
| R13 | Documentar as URLs de redirecionamento exatas do Supabase de produção e a configuração do EAS | Must | Given `OPERATIONS.md`, Then lista `reelix://auth/callback` (e variações) e as variáveis do EAS; passos reproduzíveis |
| R14 | E2E web mantém verde: rotas de título e perfil por URL no web e `+not-found` para destinos inválidos | Should | Given o build web, Then Playwright cobre abrir título por URL, perfil inexistente e rota desconhecida |

## 5. Fluxos e estados

- **Cadastro:** formulário → Supabase envia e-mail (Resend) → toque no link → app abre `auth/callback` → sessão criada → onboarding. Carregando: `LoadingState`. Erro: "Este link expirou ou já foi usado" e ação "Pedir novo link".
- **Recuperação:** esqueci a senha → e-mail → link → `auth/reset-password` → nova senha → login. Mesmos erros de link.
- **Link interno com sessão:** resolve na tabela → abre a tela; carregando e erro são os da própria tela (título: erro de provedor; perfil: "Perfil indisponível").
- **Link interno sem sessão:** guarda o destino, mostra a tela de entrada, depois do login abre o destino. Conta em exclusão (`0027`): vale a tela de conta pendente, o destino fica pendente e é descartado se a conta for desativada.
- **Convite:** "Convidar amigos" → compartilhar → quem recebe toca no link (se o aplicativo de mensagens o tornar clicável; ver R-2) → perfil → "Adicionar amigo" (regras existentes de descoberta e consentimento).
- **Notificação:** toque → resolvedor → destino; `deepLink` desconhecido → `/notifications`.
- **Vazio / cancelamento:** não se aplica além do cancelamento do menu de compartilhar (nenhuma ação).
- **Sucesso parcial:** link válido com conteúdo indisponível mostra o estado de erro da tela com opção de voltar.

## 6. Acceptance Criteria

- [ ] Given o APK de release instalado no Samsung, When a pessoa cria conta e toca no link do e-mail, Then conclui o cadastro no app.
- [ ] Given o APK, When pede recuperação e toca no link, Then redefine a senha e entra; link repetido mostra o erro de link usado.
- [ ] Given links de título, perfil, `/social` e `/notifications` (por `adb`, navegador ou notificação), Then cada um abre o destino certo; links inválidos abrem `+not-found`.
- [ ] Given perfil privado, conta desativada ou id inexistente, Then a mesma mensagem "Perfil indisponível".
- [ ] Given o link aberto sem sessão, When faz login, Then abre o destino original.
- [ ] Given `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run design:audit` (se telas mudarem) e `npm run test:e2e`, Then passam; o backend passa se houver mudança em `UserNotification`.
- [ ] Given o `eas.json`, Then o perfil de produção usa só variáveis públicas e HTTPS.

## 7. O que fazer

1. Testes primeiro: resolvedor de links (R3), callback de auth (R2), destino pendente (R7), roteamento por notificação (R8).
2. Resolvedor único de destinos (`reelix://` → rota), usado por links externos e por notificações; `+not-found` para o resto.
3. Convite: ação "Convidar amigos" e tela de perfil tratando indisponibilidade genérica (R5, R6).
4. Destino pendente após login (R7).
5. Ajustes de backend (R9) só se a validação de `deepLink` precisar aceitar título e perfil.
6. `eas.json` perfil de produção, checklist de release, docs e URLs do Supabase (R10 a R13); build do APK (`eas build`) e checklist manual no Samsung pelo usuário.

## 8. O que não fazer

- Não incluir segredo, `service_role` ou URL de desenvolvimento no perfil de produção; `EXPO_PUBLIC_*` é público.
- Não aceitar destino arbitrário de link: só a tabela de destinos permitidos.
- Não revelar se um perfil existe, é privado ou está desativado; mensagem única.
- Não colocar e-mail, nome ou token no link de convite.
- Não criar endpoint novo de backend para o convite nem mudar as regras de amizade e descoberta.
- Não ativar push remoto aqui (REELIX-006) nem pedir `POST_NOTIFICATIONS` sem push.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Dependência | Supabase de produção, Resend e URL da API (spec `0028`, passos do usuário) | Validar a spec em dois estágios: código e testes sem produção; checklist de release só depois do ambiente |
| Risco R-1   | Link de confirmação aberto no navegador do desktop ou em aparelho sem o app não completa o cadastro | Mensagem na tela do navegador/Supabase e instrução no e-mail; fora do escopo uma página web de confirmação |
| Risco R-2   | O esquema personalizado `reelix://` não vira link clicável em vários apps de mensagem (WhatsApp, Telegram, e-mail) e não funciona sem o app instalado, o que enfraquece o convite | Registrar como limitação conhecida; o convite acompanha instruções em texto; App Links HTTPS (com domínio) ficam como evolução futura |
| Risco       | Perfil e título abertos por link expõem dados a quem não deveria ver | R5: reaproveita as regras de privacidade existentes e a mensagem genérica |
| Risco       | Destino pendente vaza entre contas no mesmo aparelho | R7: descarte no logout e após uso; teste |
| Risco       | Conta em exclusão (`0027`) interage com destino pendente | Conta pendente tem prioridade; destino descartado ao desativar |
| Dependência | Aparelho Samsung e a validação manual são do usuário | Checklist reproduzível; sem `adb` no ambiente de desenvolvimento |

## 10. Resultado

- **Comando/verificação:** gates do mobile (lint, tipos, `test:coverage`, `design:audit` se houver tela, `test:e2e`), `dotnet test` se tocar o backend, `eas build --profile production --platform android` e o checklist no Samsung.
- **Evidência esperada:** testes verdes, APK de release instalado, checklist preenchido em `QA.md`.
- **Comportamento observável:** cadastro e recuperação terminam no app; links e notificações abrem o destino certo; links inválidos mostram a tela de página não encontrada.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Premissa: o convite reutiliza o perfil existente (`social-profile/<id>`) e as regras de descoberta e consentimento; não há aceite por link | R5, R6 | Não | Usuário |
| Premissa: mensagem única "Perfil indisponível" para privado, desativado e inexistente | R5 | Não | Usuário |
| Premissa: `deepLink` das notificações continua sendo gerado pelo backend e validado na tabela de destinos permitidos | R8, R9 | Não | Implementação |
| Pergunta: aceitar a limitação de links `reelix://` não clicáveis em alguns apps de mensagem (R-2) ou priorizar App Links com domínio agora? | Convite | Não (decisão do quiz foi só esquema) | Usuário |
| Pergunta: o nome exibido do app e o ícone de release são os definitivos? | R12 | Não | Usuário |
| Dependência: ambiente de produção criado (spec `0028`) para validar R1, R2, R10 no aparelho | Validação | Sim, para o checklist | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-30 | Criação | Quiz do usuário: só Android, só esquema `reelix://`, APK interno pelo EAS, destinos título, perfil, notificações/social e convite de amizade |
