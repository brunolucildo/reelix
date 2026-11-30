# 0025 — Ambiente de produção: API no Railway, banco no Supabase, deploy automático após o CI

- **Status:** aceito
- **Data:** 2026-11-30
- **Origem:** spec `0028` (`.specs/0028-ambiente-de-producao-railway.md`), plano `.plans/0028-ambiente-de-producao-railway-plan.md`; REELIX-001, REELIX-006/007 (desbloqueio) e REELIX-016 (parte de logs)

## Contexto

Só existia `Development`. Push remoto, alertas de catálogo, a purga de contas (spec `0027`) e a validação da remoção no Supabase dependem de um host sempre ligado. Decisões do usuário em 2026-11-30: API em container no Railway, PostgreSQL em projeto Supabase separado só para produção, um único ambiente (sem staging) e deploy automático após o merge em `main`.

## Decisão

1. **Imagem Docker multi-stage** (`backend/Dockerfile`, contexto `backend/`): SDK 10 compila, runtime `aspnet:10.0` roda como usuário `app` (não root), porta de `PORT` (padrão 8080), `ASPNETCORE_ENVIRONMENT=Production`. O CI constrói a imagem a cada execução (`backend`), então um Dockerfile quebrado falha antes do merge.
2. **Configuração por variáveis de ambiente, com falha rápida.** Em `Production`, a partida falha nomeando a chave que falta (`ProductionConfiguration`): `ConnectionStrings__Reelix`, `Supabase__Url`, `Supabase__ServiceRoleKey`, `Catalog__Tmdb__AccessToken`, `Catalog__Omdb__ApiKey`. `ExpoPush__*` e `Supabase__JwtSecret` são opcionais (push desligado sem elas; com chaves assimétricas o JWKS basta). Nenhum valor entra em mensagem de erro.
3. **Saúde.** `GET /health/live` (processo) e `GET /health/ready` (abre uma conexão com o banco em até 5 s, 503 caso contrário), sem detalhes e sem rate limit. Ambas devolvem `X-Reelix-Version` (`APP_VERSION`, o SHA do commit) para o smoke test distinguir a versão nova da antiga. O Railway usa `/health/ready` como healthcheck de deploy (`backend/railway.json`).
4. **Logs JSON no stdout** (`AddJsonConsole`) e um log de acesso por requisição (`RequestLoggingMiddleware`): método, **padrão de rota** (não o caminho), status, duração e `traceId`; sem query string, corpo, cabeçalhos ou usuário. Limitações aceitas: o escopo do host inclui `RequestPath` (pode ter ids de recurso, nunca e-mail nem token) e exceções do Npgsql mostram o host do banco (nunca a senha).
5. **Proxy.** `UseForwardedHeaders` (`X-Forwarded-For` e `-Proto`, limite 1) com `KnownProxies`/`KnownIPNetworks` limpos. O proxy do Railway não tem IP fixo e o contêiner só é alcançável por ele (rede privada da plataforma); o risco é um cliente forjar `X-Forwarded-For` se houver outro caminho até o contêiner, o que impactaria só o rate limit por IP de rotas sem token. Revisar se a plataforma passar a expor a porta por outro caminho.
6. **Migrations pelo pipeline, antes da publicação.** Job `deploy`: bundle do `dotnet-ef` (versão fixada em `.config/dotnet-tools.json`) aplicado com a connection string do ambiente `production` do GitHub; falha aborta o job e a versão atual continua no ar. Durante a migration a versão anterior ainda roda, então migrations seguem expand/contract.
7. **Deploy** (`.github/workflows/ci.yml`, job `deploy`): só em `push` na `main`, depois de `backend`, `mobile` e `e2e`; ligado pela variável de repositório `DEPLOY_ENABLED=true`; grupo de concorrência `deploy-production` sem cancelamento; publica com o Railway CLI fixado (`railway up backend --ci`) e roda `scripts/smoke-production.sh` (espera a versão nova responder `/health/ready` 200 e confirma `/api/v1/auth/me` sem token = 401).
8. **Uma instância.** `numReplicas: 1`. Os workers são seguros na sobreposição do deploy porque as filas usam `FOR UPDATE SKIP LOCKED` com lease (moderação, push, outbox social) e a purga usa o lock de conta; o rate limit continua por instância.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Fly.io (região São Paulo) | Latência menor para o Brasil | Mais configuração | O usuário escolheu o Railway |
| Aplicar migrations na partida da API | Um passo a menos | Várias instâncias disputam; falha derruba a API; permissão de DDL no runtime | Pipeline separado é mais seguro e auditável |
| Script SQL idempotente aplicado com `psql` | Revisável | Duas fontes (script e bundle) | O bundle usa a mesma ferramenta das migrations; o script segue como artefato de revisão |
| Staging | Valida migrations e deploy antes | Custo e manutenção | O usuário escolheu só produção; mitigado por expand/contract, aborto na migration e smoke |
| Deploy por integração GitHub do Railway | Sem token no CI | Publica sem esperar `e2e` e sem migrations ordenadas | Precisamos de ordem: checks → migrations → publicação |

## Consequências

- Cada merge em `main` (com `DEPLOY_ENABLED`) vai direto para produção; o rollback é reimplantar a versão anterior (runbook em `.docs/OPERATIONS.md`), e a migration já aplicada precisa ser compatível com ela.
- Contas, segredos e variáveis do Railway, do Supabase e do GitHub são passos manuais do usuário (runbook). Sem elas o job `deploy` fica desligado e o restante do CI não muda.
- Métricas, traces, alertas e crash reporting seguem em REELIX-016; backups excluídos pela `0027` permanecem nos backups do Supabase até o fim da retenção do plano.
