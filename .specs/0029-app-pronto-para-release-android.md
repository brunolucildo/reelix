# 0029 — App pronto para release Android: callbacks de e-mail, links internos e build de teste

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** em implementação (código, testes e docs prontos; falta o ambiente de produção e o checklist no Samsung, `QA.md` §5.5.1)
- **Slug:** app-pronto-para-release-android
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30 (implementada no código)
- **Owner:** Usuário
- **Relacionados:** REELIX-005; spec `0028` (produção, Supabase, Resend) e `.docs/OPERATIONS.md`; spec `0025` (página não encontrada); spec `0010` (notificações); spec `0009` (social); spec `0027` (conta desativada); ADR 0019 (abas e `Stack.Protected`); `mobile/app.json`, `mobile/eas.json`, `mobile/src/services/auth-redirect.ts`, `mobile/src/app/auth/callback.tsx`, `mobile/src/features/notifications/hooks/use-open-notification.ts`

## 1. Escopo

### Dentro do escopo

- **Callbacks de e-mail (cadastro e recuperação de senha):** fechar o fluxo `reelix://auth/callback` já existente contra o Supabase de produção (URLs de redirecionamento, cadastro confirmado, recuperação de senha, link expirado ou já usado) e validá-lo no aparelho.
- **Links internos por esquema `reelix://`** para: título (filme ou série), perfil de uma pessoa, `/social` e `/notifications`, e **convite de amizade**.
- **Convite de amizade:** a pessoa compartilha um link do próprio perfil (`reelix://social-profile/<accountId>`) pelo menu de compartilhar do sistema; quem abre cai no perfil e usa as regras e ações de amizade que já existem (o endpoint `GET /social/friends/{id}/profile` só devolve perfis públicos ou descobríveis para o visitante, ou com relação ativa; qualquer outro caso é 404). Sem endpoint novo de backend. Quem tem perfil privado e não descobrível é avisado de que o convite não vai funcionar até mudar a visibilidade.
- **Notificação por toque:** o toque numa notificação push passa a abrir também título e perfil (hoje só `/social` e `/notifications`), pelo mesmo caminho dos links.
- **Link com sessão pendente:** quem abre um link sem estar logado entra primeiro e, depois do login, vai ao destino original.
- **Link quebrado:** destino inexistente, id inválido ou conteúdo indisponível mostra a tela `+not-found` (spec `0025`) ou o estado de erro da própria tela, nunca tela em branco.
- **Build de release de teste:** perfil novo `production-apk` no `eas.json` (estende `production`, `android.buildType: apk`, `distribution: internal`, `environment: production`; o `production` atual, vazio, fica para o `.aab` futuro) com `EXPO_PUBLIC_API_URL`, `EXPO_PUBLIC_SUPABASE_URL` e a chave publicável do Supabase **de produção**; checklist de release (nome, versão, ícone, permissões do Android).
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
| R1  | O link de confirmação de cadastro abre o app e conclui o cadastro (fluxo PKCE: `code` trocado por sessão no mesmo aparelho em que o cadastro começou) | Must | Given o e-mail de cadastro do Supabase de produção, When a pessoa toca no link no mesmo Samsung, Then o app abre, `exchangeCodeForSession` cria a sessão, `GET /auth/me` responde 200 e ela segue para o onboarding ou a Home; teste Jest do callback cobre o caminho feliz de `signup` com `code` |
| R2 | O link de recuperação de senha abre a tela de nova senha; link expirado, já usado ou aberto em outro aparelho mostra o erro existente ("Este link de autenticação é inválido ou expirou. Solicite um novo link e tente novamente.") com a ação "Pedir novo link" (recuperação → `/forgot-password`, cadastro → `/sign-up`) além de "Voltar para entrar" | Must | Given link válido de recuperação, Then abre `auth/reset-password`; Given `error` ou `error_code` na URL, `code` inválido ou URL sem credencial, Then a mensagem acima e a ação do fluxo; teste Jest do callback (hoje inexistente) cobre `code`, `token_hash`, tokens no fragmento, `error` e URL vazia |
| R3 | Todo link `reelix://` interno resolve por uma tabela única de destinos permitidos (título, perfil, `/social`, `/notifications`, convite), com validação dos parâmetros (`provider` ∈ {`tmdb`, `omdb`}, `contentType` ∈ {`movie`, `series`}, `accountId` GUID); o que não estiver na tabela ou tiver parâmetro inválido vai para `+not-found` | Must | Given links válidos para cada destino, Then abrem a tela certa; Given `reelix://qualquer/coisa`, `reelix://title/xyz/movie/1`, `reelix://social-profile/nao-e-guid` ou `reelix://title/tmdb/movie/..`, Then `+not-found`; teste Jest da função de resolução (tabela de casos) |
| R4 | Link de título abre a tela do título (`reelix://title/<provider>/<contentType>/<externalId>`); título inexistente no provedor mostra o estado de erro da tela; o botão Voltar leva à Home quando não há histórico (o app não fecha) | Must | Given `reelix://title/tmdb/movie/603`, Then abre o título; Given um id inexistente no provedor, Then o estado de erro da tela com "Voltar"; Given app fechado e link aberto, When toca em Voltar, Then abre a Home |
| R5 | Link de perfil e convite de amizade abre `social-profile/<accountId>` respeitando a privacidade: perfil invisível ao visitante, conta desativada ou inexistente mostram a mesma tela "Perfil indisponível" (a API já responde 404 igual nos três casos), sem botão de tentar de novo; erro de rede continua com "Tentar de novo"; o próprio perfil abre a aba Perfil | Must | Given o id de uma pessoa com perfil público ou descobrível, Then mostra o perfil e as ações de amizade existentes; Given perfil privado não descobrível sem relação, conta desativada (`0027`) ou id inexistente (404), Then "Perfil indisponível" com a mesma mensagem e sem retry; Given falha de rede, Then o erro com retry; Given o próprio id (`isSelf`), Then a aba Perfil; Jest da tela distingue 404 de erro de rede |
| R6 | A pessoa compartilha o próprio convite: ação "Convidar amigos" no Social abre o menu de compartilhar do sistema com texto (que inclui a instrução "copie e cole no navegador do celular com o Reelix instalado") e o link `reelix://social-profile/<meu id>`; se o próprio perfil é privado e não descobrível, mostra antes um aviso de que o convite só funciona depois de tornar o perfil público ou descobrível, com ação para a edição do perfil | Must | Given perfil público ou descobrível, When toca na ação, Then o menu abre com a mensagem e o link; Given perfil privado não descobrível, Then o aviso e o caminho para editar o perfil; o link só contém o id da própria conta (nunca e-mail, nome ou token); web copia para a área de transferência; Jest |
| R7 | Link aberto sem sessão guarda o destino **só em memória** (não persiste se o app fechar), leva ao login e, após entrar, abre o destino; o destino pendente é descartado ao sair da conta, após o uso e quando a conta está com exclusão agendada (`0027`) | Must | Given sem sessão e `reelix://title/tmdb/movie/603`, When faz login, Then abre o título; Given logout depois, Then o destino não persiste; Given conta com exclusão agendada, Then a tela de conta pendente e o destino é descartado; teste Jest do hook |
| R8 | Toque em notificação push abre `/social`, `/notifications`, título ou perfil pelo mesmo resolvedor de R3, com cold start, e continua marcando como lida. Hoje o backend só emite `/social` e `/notifications`; o cliente fica pronto para os demais | Must | Given payload simulado com `deepLink` de cada tipo, Then abre o destino certo; Given `deepLink` fora da tabela, Then abre `/notifications`; Jest com notificações simuladas (sem depender de evento novo do backend) |
| R9 | O backend só emite `deepLink` da tabela de destinos permitidos (já valida `/social` e `/notifications`; estender para título e perfil se necessário) | Should | Given `UserNotification` com deep link fora da tabela, Then o domínio rejeita; testes de domínio |
| R10 | Perfil `production-apk` do EAS: APK interno, `environment: production`, variáveis `EXPO_PUBLIC_*` de produção definidas no ambiente `production` do EAS (sem `service_role`, sem segredo); nenhum segredo no repositório | Must | Given `eas.json`, Then o perfil existe e as variáveis vêm do ambiente `production` do EAS (`eas env:list`); `gitleaks` do CI verde; nenhuma URL de desenvolvimento em `app.json` ou `eas.json` |
| R11 | O build de release não aceita HTTP em claro nem aponta para a API local | Must | Given `APP_VARIANT` diferente de `development`, Then o plugin `withDevelopmentCleartextTraffic` devolve a configuração intacta (teste Jest do plugin) e o manifest do APK não tem `usesCleartextTraffic`; Given `EXPO_PUBLIC_API_URL` com `http://` fora de rede local, Then o app recusa subir (`services/api-url.ts`, já coberto por `api-url.test.ts`) |
| R12 | Checklist de release Android: nome, `versionCode` automático (EAS), ícone novo (spec `0026`), splash e permissões do manifest justificadas (`POST_NOTIFICATIONS` só se o push for ativado) | Must | Given o manifest gerado (`expo prebuild` ou inspeção do APK), Then toda permissão listada tem justificativa no checklist de `QA.md`; cada item do checklist tem resultado registrado após o build |
| R13 | Documentar a configuração do Supabase de produção para o app (URLs de redirecionamento permitidas `reelix://auth/callback*`, Site URL, templates de e-mail padrão com `{{ .ConfirmationURL }}` para manter o fluxo PKCE, sem `token_hash` direto no link) e a do EAS (ambiente `production` e variáveis públicas) | Must | Given `OPERATIONS.md`, Then lista as URLs, o Site URL, a regra dos templates e as variáveis do EAS; passos reproduzíveis; conferido no primeiro cadastro real |
| R14 | E2E web mantém verde e cobre os links no web (URL equivalente ao `reelix://`): título por URL, perfil indisponível (404) com a mensagem única e destino inválido em `+not-found` | Should | Given o build web, Then Playwright cobre os três casos e o axe não acusa serious/critical |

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
| Risco R-1   | Link de confirmação aberto no navegador do desktop ou em aparelho sem o app não completa o cadastro | Mensagem na tela e "Pedir novo link" (R2); fora do escopo uma página web de confirmação |
| Risco R-2   | O esquema personalizado `reelix://` não vira link clicável em vários apps de mensagem (WhatsApp, Telegram, e-mail) e não funciona sem o app instalado, o que enfraquece o convite | Registrar como limitação conhecida; o convite acompanha instruções em texto; App Links HTTPS (com domínio) ficam como evolução futura |
| Risco       | Perfil e título abertos por link expõem dados a quem não deveria ver | R5: reaproveita as regras de privacidade existentes (a API já responde 404 igual para invisível, desativado e inexistente) e a mensagem única |
| Risco       | O Android não verifica esquemas personalizados: outro app pode registrar `reelix://` e interceptar o callback de autenticação | O cliente usa PKCE (o `code` interceptado não vale sem o verificador guardado no aparelho); manter o fluxo PKCE e os templates padrão do Supabase (R13), sem `token_hash` direto; App Links HTTPS reduzem isso no futuro |
| Risco       | PKCE: o link aberto em outro aparelho ou navegador que não iniciou o cadastro falha na troca do `code` | R2: mensagem e "Pedir novo link"; instrução no e-mail e na tela de cadastro de abrir o link no mesmo aparelho |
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
| Premissa: `deepLink` das notificações continua sendo gerado pelo backend e validado na tabela de destinos permitidos (hoje `UserNotification` só aceita `/social` e `/notifications`) | R8, R9 | Não | Implementação |
| ~~Premissa: destino pendente só em memória~~ **Confirmado em 2026-11-30:** se o app fechar entre o link e o login (ou durante o e-mail de confirmação), o destino se perde e a pessoa cai na Home | R7 | — | Usuário |
| Premissa de implementação: o ponto único de validação dos links é o `+native-intent` (`redirectSystemPath`) do expo-router mais o resolvedor compartilhado com as notificações; a escolha final vai para o plano/ADR | R3, R8 | Não | Implementação |
| ~~Pergunta: aceitar a limitação de links `reelix://` não clicáveis (R-2)?~~ **Decidido em 2026-11-30:** aceitar; o texto do convite traz o link e a instrução "copie e cole no navegador do celular com o Reelix instalado"; App Links HTTPS ficam para quando houver domínio | Convite | — | Usuário |
| ~~Pergunta: nome e ícone~~ **Confirmado em 2026-11-30:** "Reelix" e o ícone da spec `0026` valem para o APK de teste | R12 | — | Usuário |
| Dependência: ambiente de produção criado (spec `0028`) para validar R1, R2, R10 no aparelho | Validação | Sim, para o checklist | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-30 | Criação | Quiz do usuário: só Android, só esquema `reelix://`, APK interno pelo EAS, destinos título, perfil, notificações/social e convite de amizade |
| 2026-11-30 | Refinada: copy de erro do callback preservada e ação "Pedir novo link" por fluxo (R2); validação de parâmetros e allow-list (R3); "Voltar" leva à Home (R4); 404 de perfil tratado sem retry e `isSelf` (R5); aviso de convite com perfil privado, que a API devolveria 404 (R6); destino pendente só em memória e descarte na conta pendente (R7); backend só emite `/social` e `/notifications` hoje (R8); perfil EAS `production-apk` (R10); verificação do plugin de tráfego em claro (R11); manifest e permissões (R12); templates PKCE e Site URL (R13); riscos de interceptação do esquema e de PKCE em outro aparelho | Auditoria contra o código: `callback.tsx` já usa PKCE e tem copy própria, `GetFriendProfileUseCase` devolve 404 igual para invisível, desativado e inexistente, `UserNotification` só aceita `/social` e `/notifications`, `eas.json` tem `production` vazio, o plugin de tráfego em claro já depende de `APP_VARIANT` |
| 2026-11-30 | Decisões do usuário registradas: limitação do link aceita com instrução no texto do convite; destino pendente só em memória; nome e ícone confirmados; implementar o código antes do ambiente de produção (APK de produção e checklist depois) | Quiz após o refinamento |
| 2026-11-30 | Implementada no app: lista de destinos e `+native-intent`, destino pendente em memória, toque em notificação, callback com "Pedir novo link", perfil indisponível (404) e link do próprio perfil (inclui conta sem linha de perfil, que a API responde 404), "Convidar amigos", perfil `production-apk`, ADR 0026. **R9 não feito** (nenhum evento do backend gera link de título ou perfil). No web, parâmetros inválidos de título mostram o aviso da tela e perfil inexistente mostra "Perfil indisponível" (R14); a página não encontrada vale para rotas sem arquivo. Jest 193, E2E 37; as telas novas não foram recapturadas (`design:capture`) | Plano `.plans/0029-app-pronto-para-release-android-plan.md` |
