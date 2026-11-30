# 0028 — Primeiro ambiente de produção (Railway + Supabase)

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** em implementação (código e CI prontos; falta o ambiente real: contas, segredos, primeiro deploy, exercício de rollback e restauração)
- **Slug:** ambiente-de-producao-railway
- **Data:** 2026-11-30
- **Atualizado em:** 2026-11-30 (implementada no código)
- **Owner:** Usuário
- **Relacionados:** REELIX-001 (migrations por ambiente), REELIX-006 (push remoto), REELIX-007 (alertas de catálogo), REELIX-016 (logs, métricas e alertas), REELIX-018 (termos TMDB/OMDb); `.docs/ARCHITECTURE.md` (lacunas: só `Development`, workers exigem hosting contínuo, rate limit em memória); spec `0027` (remoção real no Supabase exige `ServiceRoleKey`); `.github/workflows/ci.yml`

## 1. Escopo

### Dentro do escopo

- **Imagem:** `Dockerfile` da API (`backend/Reelix.Api`, .NET 10), multi-stage, usuário não root, sem segredos na imagem.
- **Ambiente `Production`:** configuração por variáveis de ambiente, validadas na partida (falha rápida). Obrigatórias: `ConnectionStrings__Reelix`, `Supabase__Url`, `Supabase__ServiceRoleKey`, `Catalog__Tmdb__AccessToken`, `Catalog__Omdb__ApiKey`. Opcionais: `Supabase__JwtSecret` (só se o projeto usar chave HS256 legada; com chaves assimétricas o JWKS do `Authority` basta), `Supabase__Audience`, `ExpoPush__*` (push fica desligado sem elas), `Cors__AllowedOrigins__*`. Já existem hoje: validação de `ConnectionStrings:Reelix` e de `Supabase:Url` HTTPS; o resto é novo.
- **Railway:** serviço da API com os workers (`CommentModerationWorker`, `AccountPurgeWorker`, `SocialNotificationWorker`, `NotificationDeliveryWorker`) sempre ligados; uma única instância; segredos no gerenciador de variáveis do Railway.
- **Banco:** projeto Supabase novo, só de produção; migrations EF aplicadas no deploy, antes de a nova versão receber tráfego.
- **Deploy:** job no CI que roda após `backend`, `mobile` e `e2e` verdes em `main` e publica automaticamente no Railway.
- **Saúde:** `GET /health/live` (processo) e `GET /health/ready` (banco), sem dados sensíveis, usados pelo healthcheck do Railway.
- **Logs:** logging estruturado em JSON no stdout, com correlação por requisição, sem PII nem tokens (primeira parte de REELIX-016).
- **Operação:** runbook de deploy, rollback, rotação de segredos e restauração de backup em `.docs/`; ADR.
- **HTTPS e proxy:** cabeçalhos encaminhados (`X-Forwarded-*`) respeitados atrás do Railway, para rate limit por IP e esquema corretos.
- **Supabase de produção (passos de runbook, sem código):** URL do site e URLs de redirecionamento para o cadastro e a recuperação de senha do app, remetente SMTP próprio (o SMTP padrão do Supabase tem limite baixo e não serve para produção), conexão ao banco pelo *session pooler* ou conexão direta (o *transaction pooler* quebra prepared statements do Npgsql).
- **Mobile:** `EXPO_PUBLIC_API_URL` e Supabase de produção documentados para o build de release (a geração do build EAS não entra).

### Fora do escopo

- Staging/pré-produção (decisão do usuário: só produção); ver risco R-1 da §9.
- Métricas, traces, alertas e crash reporting (continuam em REELIX-016).
- Build e publicação nas lojas (REELIX-005); validação do push remoto no aparelho (REELIX-006 depende deste ambiente, mas é outra spec).
- Domínio próprio e CDN (usa o domínio `*.up.railway.app` até decisão).
- Rate limit distribuído (hoje por instância; uma instância basta).
- Escala horizontal e múltiplas instâncias.
- Confirmar termos comerciais do TMDB/OMDb (REELIX-018; é pendência do usuário e bloqueia o lançamento público, não o ambiente).

## 2. Contexto

Só existe `Development`: a API roda na máquina local contra o Supabase de desenvolvimento. Não há Dockerfile, healthcheck, deploy nem configuração de produção. Push remoto, alertas de catálogo e a remoção real de contas dependem de um host sempre ligado. O usuário escolheu Railway para a API, um projeto Supabase separado para o banco, um único ambiente e deploy automático após o merge em `main`.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Operador (deploy e incidentes) e todo usuário final do app publicado |
| Decisão ou ação que muda | O app passa a ter uma API pública e estável; o deploy deixa de ser manual |
| Resultado esperado       | `main` verde publica sozinho; a API responde por HTTPS com banco e login de produção |
| Métrica de sucesso       | Deploy automático concluído em ≤ 15 min após o CI; `/health/ready` 200; rollback em ≤ 10 min |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Imagem Docker da API, multi-stage, usuário não root, sem segredos, escutando em `PORT` | Must | Given o Dockerfile, When `docker build` e `docker run` com variáveis de teste, Then a API sobe e responde `/health/live`; `docker history` sem segredos |
| R2  | Em `Production`, configuração obrigatória faltando (lista na §1) derruba a partida com mensagem que nomeia a chave (nunca o valor); chave opcional ausente só desliga o recurso e registra um aviso | Must | Given cada chave obrigatória ausente, When inicia em `Production`, Then falha na partida citando a chave, uma a uma (teste parametrizado); Given `ExpoPush__*` ausente, Then sobe com push desligado |
| R3  | `/health/live` (200 sem tocar no banco) e `/health/ready` (200 só com banco acessível, 503 caso contrário, timeout de 5 s), públicos, fora do rate limit e sem detalhes internos; em `Production`, `/swagger`, `/openapi` e `/api/v1/dev/*` não existem (já é assim fora de `Development`) | Must | Given banco indisponível, When `GET /health/ready`, Then 503 sem stack nem host; Given tudo ok, Then 200; Given `Production`, When `GET /swagger/index.html` e `/api/v1/dev/auth/config`, Then 404 |
| R4  | Migrations EF aplicadas por etapa própria do job de deploy (bundle do `dotnet-ef` fixado em `.config/dotnet-tools.json`), antes de publicar a nova versão; falha aborta o deploy e mantém a versão anterior. A versão anterior continua rodando durante a migration, então toda migration precisa ser compatível com ela (R11) | Must | Given migration inválida, When o deploy roda, Then o job falha, a publicação não acontece e a versão anterior continua atendendo; Given deploy concluído, Then `__EFMigrationsHistory` de produção lista todas as migrations do repositório (inventário de REELIX-001) |
| R5  | Workers rodam em uma única instância (sem execução duplicada) e encerram limpo no SIGTERM; a sobreposição entre a versão nova e a antiga durante o deploy é a menor possível e os workers toleram esse intervalo | Must | Given o serviço Railway, Then réplicas = 1 e a sobreposição configurada conforme a documentação do Railway, ambas registradas no runbook; Given SIGTERM, Then o host para dentro de 30 s (teste do host ou verificação local do contêiner); Given dois ciclos simultâneos de worker, Then não há notificação nem purga duplicada (verificado nos workers existentes ou corrigido) |
| R6  | Job de deploy no CI só roda em `push` na `main`, depois de `backend`, `mobile` e `e2e` verdes, com token do Railway e a connection string das migrations em segredos do ambiente `production` do GitHub, e com grupo de concorrência próprio e `cancel-in-progress: false` (um deploy em andamento nunca é cancelado por um push novo; o seguinte espera) | Must | Given PR, Then não há deploy; Given merge em `main` com checks verdes, Then o deploy dispara; Given dois merges seguidos, Then os deploys rodam em fila, sem cancelamento no meio |
| R7  | Segredos (`ConnectionStrings__Reelix`, `Supabase__ServiceRoleKey`, `Supabase__JwtSecret` se houver, tokens TMDB/OMDb/Expo) só no Railway e, o que o pipeline precisa (token do Railway, connection string de migrations), no GitHub Secrets do ambiente `production`; nenhum no repositório, imagem ou log | Must | Given o gitleaks do CI e a revisão da imagem, Then 0 achados; teste confirma que logs não incluem valores de configuração |
| R8  | CORS em produção só com as origens configuradas (vazio por padrão; app nativo não usa CORS) | Must | Given origem não listada, When preflight, Then sem `Access-Control-Allow-Origin` |
| R9  | `X-Forwarded-For/Proto` respeitados atrás do Railway (o proxy do Railway não tem IP fixo, então a confiança é por rede privada do contêiner; registrar a premissa e o risco de spoof no ADR); o limitador (chave: `sub`, depois IP) usa o IP real nas rotas sem token | Must | Given requisição sem token com `X-Forwarded-For`, Then o limitador usa o IP encaminhado e `Request.Scheme` é `https`; teste de integração |
| R10 | Logs JSON no stdout, com `traceId`, método, rota, status e duração; sem PII, tokens, e-mails ou corpo de requisição | Must | Given uma requisição autenticada, Then o log tem os campos e nenhum token/e-mail; teste |
| R11 | Rollback documentado e testado: reimplantar a versão anterior pelo Railway; migrations compatíveis com a versão anterior (expand/contract) | Must | Given o runbook, When simulado, Then a versão anterior volta em ≤ 10 min |
| R12 | Backup do banco: usar o do plano Supabase (Pro, diário ou PITR) e registrar a política e o prazo de retenção, inclusive que dados excluídos pela `0027` permanecem nos backups até esse prazo (a política de privacidade deve dizer isso); restauração testada uma vez | Should | Given o runbook, Then há passos, prazo de retenção e data da última restauração de teste |
| R13 | Smoke pós-deploy no CI, com retry (até 5 min): `GET /health/ready` = 200 e `GET /api/v1/auth/me` sem token = 401 (prova que autenticação e roteamento subiram; o catálogo exige login, então não serve de smoke) | Should | Given deploy concluído, Then o job falha se qualquer das duas verificações falhar |
| R14 | Documentação: `ARCHITECTURE.md` (Production, REELIX-001/016 atualizados), `DEVELOPMENT.md`, `QA.md`, runbook e ADR | Must | Given a mudança, Then os docs refletem o ambiente real |

## 5. Fluxos e estados

- **Caminho feliz:** merge em `main` → CI verde → job de deploy aplica migrations → publica a imagem no Railway → healthcheck passa → smoke passa.
- **Falha antes do tráfego:** migration ou healthcheck falha → o Railway mantém a versão anterior; o job vermelho avisa por e-mail do GitHub.
- **Banco indisponível em runtime:** `/health/ready` 503; endpoints com banco retornam 503 padronizado (ProblemDetails), o app mostra o estado de erro já existente.
- **Segredo faltando/errado:** partida falha (R2); healthcheck nunca fica verde; deploy permanece na versão anterior.
- **Rollback:** reimplantar a versão anterior; se a migration já foi aplicada, ela precisa ser compatível (R11); migrations destrutivas seguem expand/contract em duas releases.
- **Sucesso parcial:** deploy ok e smoke falha → job vermelho, versão atual mantida e decisão manual de rollback.

## 6. Acceptance Criteria

- [ ] Given o Dockerfile, Then a imagem sobe localmente com variáveis de teste e `/health/live` responde.
- [ ] Given configuração obrigatória ausente em `Production`, Then a partida falha citando a chave.
- [ ] Given `/health/ready` com banco ok e com banco fora, Then 200 e 503 respectivamente.
- [ ] Given merge em `main` com checks verdes, Then o job de deploy publica e o smoke passa; em PR, não há deploy.
- [ ] Given os logs de uma requisição autenticada, Then há JSON com `traceId` e nenhum token ou e-mail.
- [ ] Given o runbook, Then deploy, rollback, rotação de segredo e restauração estão descritos e o rollback foi exercitado uma vez.
- [ ] Given `Production`, Then `/swagger` e `/api/v1/dev/*` retornam 404 e `__EFMigrationsHistory` do banco de produção lista todas as migrations.
- [ ] Given dois merges seguidos em `main`, Then os deploys rodam em fila e nenhum é cancelado no meio.
- [ ] Given `dotnet build`, `dotnet test`, `scripts/coverage-gate.py --min 97` e os gates do mobile, Then passam.

## 7. O que fazer

1. Testes primeiro: validação de configuração em `Production` (R2), health (R3), forwarded headers (R9), campos e vazamento de log (R10).
2. `/health/*`, validação de opções, `UseForwardedHeaders`, logging JSON, `appsettings.Production.json` sem segredos.
3. `Dockerfile` e `.dockerignore`; teste local de `docker build/run`.
4. Etapa de migrations (bundle EF `dotnet ef migrations bundle` ou comando `--migrate-only` da API) executada antes do deploy.
5. Job `deploy` em `ci.yml` (Railway CLI, token em segredo do ambiente `production` do GitHub) + smoke.
6. Runbook, ADR, docs; passos manuais do usuário listados (criar projeto Supabase, serviço Railway, segredos).

## 8. O que não fazer

- Não commitar segredo nem `service_role` no app; `EXPO_PUBLIC_*` é público.
- Não apontar o ambiente de produção para o banco de desenvolvimento.
- Não aplicar migration à mão em produção fora do pipeline (exceto emergência registrada).
- Não escalar para mais de uma instância (workers e rate limit em memória).
- Não logar corpo de requisição, e-mails, tokens ou valores de configuração.
- Não incluir métricas/alertas aqui (REELIX-016).

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Risco R-1   | Sem staging, migration e deploy vão direto à produção | Migrations expand/contract, teste das migrations em Testcontainers no CI, aborto do deploy se falhar, backup Supabase antes de migration destrutiva; reavaliar staging antes do lançamento público |
| Risco       | Deploy automático após cada merge publica regressão | `e2e` e testes são obrigatórios em `main`; smoke pós-deploy; rollback ≤ 10 min |
| Risco       | Railway sem região no Brasil: latência maior para o app | Aceita no início; medir e reavaliar |
| Risco       | Workers duplicados se houver mais de uma réplica, ou durante a sobreposição do deploy | R5; réplicas = 1, sobreposição mínima, workers idempotentes (verificar na implementação) |
| Risco       | Runner do GitHub é IPv4 e a conexão direta do Supabase pode ser só IPv6 | Usar o *session pooler* na connection string de migrations; validar no primeiro deploy |
| Risco       | `X-Forwarded-For` forjável se o proxy não for o único caminho até o contêiner | R9; expor só pelo domínio público do Railway; revisar no ADR |
| Risco       | E-mails de cadastro e recuperação sem SMTP próprio ficam bloqueados por limite do Supabase | Configurar SMTP no projeto de produção (runbook) antes de abrir o app |
| Risco       | Plano Free do Supabase pausa o projeto por inatividade e sem backup | Usar Pro antes do lançamento; Free só para teste do pipeline |
| Dependência | Contas Railway e Supabase de produção, token do Railway (ação do usuário) | Runbook passo a passo; sem elas a spec fica em implementação parcial |
| Dependência | REELIX-018 (termos TMDB/OMDb) antes do lançamento público | Pendência do usuário; não bloqueia o ambiente |
| Dependência | Chave `service_role` de produção para a remoção real de contas (spec `0027`) | Segredo no Railway; validar a exclusão real após o primeiro deploy |

## 10. Resultado

- **Comando/verificação:** `docker build` + `docker run` local; `dotnet test` (incluindo novos testes), gates do mobile, execução do job de deploy em `main`, `curl /health/ready` em produção.
- **Evidência esperada:** deploy automático concluído, healthcheck verde, logs JSON no Railway, rollback exercitado.
- **Comportamento observável:** o app de release fala com a API de produção por HTTPS e o login usa o Supabase de produção.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| Premissa: domínio `*.up.railway.app` por enquanto | R8, URL do app | Não | Usuário |
| ~~Premissa: Supabase Pro antes do lançamento público; Free para validar o pipeline~~ **Decidido em 2026-11-30:** pipeline no Free, Pro antes de ter usuários reais | R12 | — | Usuário |
| Premissa: migrations aplicadas por bundle EF no CI, não pela API na partida | R4 | Não | Implementação (registrar no ADR) |
| Premissa: GitHub Environment `production` com o token do Railway; o usuário o cria | R6 | Sim, para o deploy real | Usuário |
| Pergunta: o usuário já tem conta Railway e quer criar o projeto Supabase de produção agora ou depois do código? | Sequência | Não | Usuário |
| ~~Pergunta: qual provedor de SMTP?~~ **Decidido em 2026-11-30: Resend** (exige um domínio próprio para o remetente: SPF/DKIM) | Cadastro e recuperação de senha | — | Usuário |
| ~~Premissa: região~~ **Decidido em 2026-11-30: EUA leste** para Railway e Supabase (juntos, para reduzir a latência API↔banco; nenhum tem região no Brasil no plano inicial) | Latência | — | Usuário |
| ~~Staging~~ **Decidido em 2026-11-30:** manter só produção até o lançamento; reavaliar staging ou aprovação manual antes do lançamento público | R-1 | — | Usuário |
| Pergunta: alerta de falha de deploy só por e-mail do GitHub basta? | R6 | Não | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-30 | Refinada: chaves obrigatórias x opcionais (R2); health sem rate limit e sem Swagger em produção (R3); bundle `dotnet-ef` e inventário (R4); SIGTERM e sobreposição de workers (R5); concorrência sem cancelamento e segredos de migrations no GitHub (R6, R7); forwarded headers como premissa de risco (R9); smoke com `/auth/me` = 401 em vez de catálogo, que exige login (R13); retenção em backups (R12); Auth do Supabase e SMTP e tipo de pooler no escopo e riscos | Auditoria contra o código: catálogo exige autenticação, `JwtSecret` é opcional, `ConnectionStrings` e `Supabase:Url` já validados, `dotnet-ef` fixado em 10.0.13, limitador usa `sub` e IP |
| 2026-11-30 | Criação | Quiz do usuário: Railway, Supabase separado, só produção, deploy automático após merge |
| 2026-11-30 | Implementada no código: `ProductionConfiguration`, `/health/*` com `X-Reelix-Version`, logs JSON e de acesso, forwarded headers, `Dockerfile`, `railway.json`, job `deploy` (desligado por `DEPLOY_ENABLED`), `scripts/smoke-production.sh`, ADR 0025, `.docs/OPERATIONS.md`; a imagem foi validada localmente (live 200, ready 503 sem banco e 200 com banco, usuário não root, SIGTERM em 0,2 s) e o bundle de migrations foi aplicado duas vezes em PostgreSQL 17 (11 migrations). `docker build` completo não rodou nesta máquina (proxy sem a CA do NuGet dentro do build): o CI passa a construí-lo | Plano `.plans/0028-ambiente-de-producao-railway-plan.md` |
| 2026-11-30 | Decisões do usuário registradas: Resend, EUA leste, pipeline no Free e Pro antes do lançamento, só produção até o lançamento | Quiz após o PR |
