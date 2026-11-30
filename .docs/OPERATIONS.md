# OPERATIONS.md — produção (Railway + Supabase)

Runbook do ambiente `Production` (spec `0028`, ADR `0025`). O código vence: se algo aqui divergir de `backend/`, `.github/workflows/ci.yml` ou `backend/railway.json`, corrija este arquivo na mesma mudança.

## 1. Visão

| Peça | Onde | Observação |
| ---- | ---- | ---------- |
| API + workers | Railway, 1 réplica, imagem de `backend/Dockerfile` | `railway.json`: healthcheck `/health/ready`, reinício em falha |
| Banco + login | Projeto Supabase **só de produção** | Nunca o projeto de desenvolvimento |
| Deploy | Job `deploy` do CI | Só `main`, depois de `backend`, `mobile` e `e2e`; precisa de `DEPLOY_ENABLED=true` |
| Segredos | Variáveis do serviço no Railway + segredos do ambiente `production` no GitHub | Nada no Git, na imagem ou nos logs |

## 2. Configuração inicial (uma vez, pelo dono do projeto)

1. **Supabase:** criar um projeto novo para produção (decisão de 2026-11-30: validar o pipeline no plano Free e passar para o Pro antes de ter usuários reais, porque o Free pausa por inatividade e não tem backup). Em Authentication: URL do site e URLs de redirecionamento do app (cadastro e recuperação de senha) e **SMTP próprio com o Resend** (decisão de 2026-11-30; exige um domínio seu com SPF/DKIM; o SMTP padrão tem limite baixo). Anotar `Project URL`, a chave `service_role` e a connection string do **session pooler** (porta 5432 do pooler; o transaction pooler quebra prepared statements; a conexão direta pode ser só IPv6 e o runner do GitHub é IPv4). Região: **EUA leste**, a mesma do Railway (decisão de 2026-11-30).
2. **Railway:** criar projeto (região EUA leste) e serviço (ex.: `reelix-api`), sem repositório ligado (o deploy vem do CI). Variáveis do serviço:

| Variável | Valor |
| -------- | ----- |
| `ConnectionStrings__Reelix` | connection string do Supabase de produção |
| `Supabase__Url` | `https://<ref>.supabase.co` |
| `Supabase__ServiceRoleKey` | chave `service_role` (só servidor) |
| `Supabase__JwtSecret` | **só** se o projeto usar chave HS256 legada |
| `Catalog__Tmdb__AccessToken` | token de leitura do TMDB |
| `Catalog__Omdb__ApiKey` | chave do OMDb |
| `Cors__AllowedOrigins__0` | origem do app web, se existir (o app nativo não usa CORS) |
| `ExpoPush__Enabled` e `ExpoPush__ProjectId`, `ExpoPush__AccessToken` | só ao ativar o push (REELIX-006) |

   Gerar o domínio público do serviço (`*.up.railway.app`) e criar um **project token** (Settings → Tokens) do ambiente de produção.
3. **GitHub:** ambiente `production` (Settings → Environments), com os segredos `RAILWAY_TOKEN` (project token) e `MIGRATIONS_CONNECTION_STRING` (session pooler com permissão de DDL). Variáveis de repositório: `RAILWAY_SERVICE` (nome do serviço), `PRODUCTION_API_URL` (`https://<domínio>`) e, por último, `DEPLOY_ENABLED=true`.
4. **Primeiro deploy:** rodar o workflow em `main` (ou fazer um merge). Conferir o job `deploy` (migrations, publicação, smoke) e `__EFMigrationsHistory` com todas as migrations do repositório (inventário de REELIX-001).
5. **Mobile:** o build de release usa `EXPO_PUBLIC_API_URL=https://<domínio>`, `EXPO_PUBLIC_SUPABASE_URL` e a chave publicável do Supabase **de produção** (variáveis do EAS; nunca a `service_role`).

## 3. Deploy

Automático a cada `push` em `main` com os checks verdes: constrói o bundle de migrations, aplica no banco de produção, publica no Railway (`APP_VERSION` = SHA) e faz o smoke (`scripts/smoke-production.sh`). Deploys seguem em fila, nunca são cancelados no meio. Falha na migration: nada é publicado e a versão atual continua. Falha no healthcheck/smoke: o Railway mantém a versão anterior (healthcheck) ou o job fica vermelho (smoke); decidir o rollback.

Regra de migration: **expand/contract**. A versão anterior continua rodando durante a migration e depois de um rollback, então não remova nem renomeie coluna em uma release só: primeiro adicione e migre o uso, na release seguinte remova.

## 4. Rollback

1. No Railway, abrir o serviço → Deployments → versão anterior saudável → **Redeploy** (alvo: ≤ 10 min).
2. `GET /health/ready` deve responder 200; conferir `X-Reelix-Version` com o SHA anterior.
3. A migration aplicada fica; ela é compatível com a versão anterior pela regra acima. Corrija para frente em um novo merge.
4. Registre o incidente (data, causa, ação) no histórico do ADR ou em um item novo de `ARCHITECTURE.md`.

> O rollback ainda **não foi exercitado em produção** (não há produção); exercitar uma vez após o primeiro deploy real e anotar a data aqui: `____`.

## 5. Rotação de segredo

Trocar no provedor (Supabase/TMDB/OMDb), atualizar a variável no Railway (o serviço reinicia) e, se for a connection string, também `MIGRATIONS_CONNECTION_STRING` no GitHub. Conferir `/health/ready`. Nunca cole o valor em chat, issue ou log.

## 6. Backup e restauração

Backups são do Supabase (plano Pro: diário ou PITR; registrar aqui o prazo de retenção contratado: `____`). Dados excluídos pela spec `0027` permanecem nos backups até esse prazo; a política de privacidade deve dizer isso. Restauração: restaurar em um projeto novo, validar contagens e só então trocar `ConnectionStrings__Reelix`. Data do último teste de restauração: `____`.

## 7. App Android de release (spec `0029`, ADR 0026)

1. **Supabase de produção → Authentication → URL Configuration:** Site URL do projeto (uma URL `https` válida; ela só é usada se o redirecionamento falhar) e, em Redirect URLs, `reelix://auth/callback` e `reelix://auth/callback**` (com query). Mantenha os **templates de e-mail padrão** (`{{ .ConfirmationURL }}`): o app usa PKCE e o link volta com `?code=`; não troque por um link com `token_hash` direto (o Android não verifica esquemas personalizados e outro app poderia interceptar o link).
2. **EAS:** no ambiente `production` do projeto (Project settings → Environment variables, ou `eas env:create`), defina `EXPO_PUBLIC_API_URL` (`https://<domínio da API>`), `EXPO_PUBLIC_SUPABASE_URL` e `EXPO_PUBLIC_SUPABASE_PUBLISHABLE_KEY` **de produção**. São variáveis públicas: nunca a `service_role`.
3. **Build do APK de teste:** `eas build --profile production-apk --platform android` (perfil em `mobile/eas.json`; `versionCode` automático). Instale o APK no Samsung pelo link do EAS e siga `QA.md` §5.5.1.
4. **Limitação conhecida:** links `reelix://` não são clicáveis em vários apps de mensagem e só abrem com o app instalado; o texto do convite pede para copiar e colar no navegador. App Links HTTPS ficam para quando houver domínio.

## 8. Moderação pela API (spec `0030`, ADR 0027)

O dono trata as denúncias pela API, sem tela de administração. As rotas só existem com a chave configurada.

1. **Gerar a chave** (32 bytes aleatórios, nunca reutilizada): `openssl rand -hex 32`. Defina `Admin__ApiKey` no serviço do Railway (o serviço reinicia). Sem a variável, `/api/v1/admin/*` responde 404 e a partida registra o aviso "Admin:ApiKey ... off".
2. **Chamar** (a chave vai no cabeçalho `X-Admin-Key`, nunca na URL; o grupo aceita 20 chamadas por minuto no total):

```bash
curl -s -H "X-Admin-Key: $ADMIN_KEY" "https://<domínio>/api/v1/admin/reports?status=open"
curl -s -H "X-Admin-Key: $ADMIN_KEY" "https://<domínio>/api/v1/admin/reports/<id>"
curl -s -X POST -H "X-Admin-Key: $ADMIN_KEY" -H "Content-Type: application/json" -d '{"action":"hide"}' "https://<domínio>/api/v1/admin/reports/<id>/resolve"
```

3. **Revisar** uma denúncia: o detalhe mostra o conteúdo como foi denunciado (`savedContent`) e como está agora (`currentContent`). `hide` oculta o comentário (estado `blocked`), a avaliação (privada, para sempre) ou o perfil (nome, bio e avatar voltam ao padrão e deixa de ser público e descobrível); `dismiss` só fecha. Ocultar conteúdo que já não existe responde 409: descarte a denúncia.
4. **Rotacionar a chave:** gere outra, troque a variável no Railway e descarte a antiga. Não cole a chave em chat, issue ou log.
5. **Retenção:** denúncias fechadas são apagadas 12 meses depois (job diário); as abertas ficam até serem tratadas. Dados excluídos pela `0027` continuam nos backups do Supabase até o fim da retenção do plano.

## 9. Diagnóstico

- Logs: Railway → serviço → Logs (JSON; filtre por `"LogLevel":"Error"` ou pelo `TraceId`). O log de acesso traz método, padrão de rota, status e duração; não traz query, corpo, cabeçalhos nem e-mail.
- Partida falhou com `Configure <Chave> before starting the API in Production`: falta a variável indicada.
- `/health/ready` 503: banco inacessível (connection string, pooler, projeto Supabase pausado).
- Workers: uma réplica só; as filas usam `FOR UPDATE SKIP LOCKED` com lease, então a sobreposição do deploy não duplica entregas.
