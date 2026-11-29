# Plano — Testes E2E com Playwright sobre o Expo web

- **Status:** concluído (2026-11-29; 21 testes E2E, job `e2e` no CI, ADR 0022)
- **Slug:** 0023-testes-e2e-playwright-expo-web
- **Spec:** `.specs/0023-testes-e2e-playwright-expo-web.md`
- **Data:** 2026-11-29

## Contexto

`0020`, `0021` e `0022` estão na `claude/busy-turing-v20qza` (PR #17): telas finais, `backend/Reelix.E2EHost` (PostgreSQL em contêiner, JWT HS256, catálogo `900001`/`900002`/`900101`, `GET /e2e/ready`) e Jest no mobile. A harness de capturas da `0020` já provou `expo start --web` com `web.output: "server"` e sessão injetada em `localStorage['reelix-auth-session']`. O `Alert.alert` não existe mais (`0020`). Linha de base: 0 E2E.

## Objetivo

R1 a R14 da spec: projeto `e2e/` com Playwright, sessão injetada sem refresh, jornadas de busca/tracking, coleções, perfil/privacidade, logout e rota protegida, erro e isolamento, axe nas telas principais, login simulado e job `e2e` no CI.

## Não-objetivos

Nativo (push, `SecureStore`, deep link, TalkBack), Supabase real, regressão visual por pixel, outros navegadores, web como plataforma de produto.

## Usuários e permissões

Cada teste cria `sub` novos (usuários fictícios); isolamento entre A e B é afirmado pela interface.

## Fluxos e estados

Os da spec §5.

## Requisitos

R1 a R14 da spec.

## Contratos de dados

Nenhum novo. O E2E consome o catálogo do stub (contrato da `0021`).

## Integrações

Supabase só simulado no navegador (`page.route` em `**/auth/v1/**`); API real do host de E2E; nenhuma rede externa.

## Decisões e premissas

- `@playwright/test` **1.63.0**: mesma versão do Chromium pré-instalado neste ambiente; o CI instala o Chromium da versão do lockfile. `@axe-core/playwright` **4.14.0** (MPL-2.0, devDependency de `e2e/`, fora do bundle), com `overrides` de `playwright-core` em 1.63.0 (o peer instalava 1.65.1 e os tipos de `Page` divergiam).
- Usuário novo precisa de onboarding concluído para ver a Home: a fixture conclui o onboarding pela API (`POST /api/v1/onboarding/complete`) antes das jornadas que não são sobre ele.
- `EXPO_PUBLIC_SUPABASE_URL` e `Supabase__Url` apontam para a própria API de teste (`https://localhost:<porta>`), então qualquer chamada do supabase-js que escape da interceptação cai na máquina e reprova o teste.
- **Mudou durante a implementação (2026-11-29):** o Metro de desenvolvimento ficou sem memória depois de algumas dezenas de páginas, mesmo com 6 GB de heap, e o export `--dev` quebra o app (chunks de rota com o mesmo nome se sobrescrevem). O app passou a rodar como **build web de produção** (`expo export -p web` + `expo serve`, porta 8087) e, como esse build só aceita API HTTPS, o host de E2E escuta em `https://localhost:5135` com o certificado de desenvolvimento do .NET (`ignoreHTTPSErrors` no navegador e nas requisições). Sem mudança no app nem no `app.json`. O `globalSetup` de aquecimento do Metro (R12) deixou de ser necessário e foi removido. ADR 0022.
- **Achados viram dívida, não ajuste no app:** login no web cai em `/(tabs)` (dívida 18; o teste de sucesso do login fica com `test.fail`), checkbox/switch sem `aria-checked` (dívida 19), violações do axe numa lista nomeada (dívida 20).
- Viewport 390 x 844, só Chromium, `reducedMotion: 'reduce'`.

## Abordagem (fatias)

1. Infra: `e2e/` (package, config, webServer com build de produção, fixtures de sessão, API e guarda de `auth/v1`) + teste de sessão sem refresh (R1 a R4).
2. Busca, detalhe, marcar como assistido e histórico (R5).
3. Coleções: favoritos, quero assistir, lista nova; remover (R6).
4. Perfil e privacidade com dois usuários (R7); logout e rota protegida (R8).
5. Erro com toast e "Tentar novamente"; isolamento A/B (R9).
6. axe e capturas (R10); login simulado (R11).
7. Estabilidade (R12), job `e2e` (R13), docs (R14), ADR.

## Arquivos previstos

`e2e/**`, `.github/workflows/ci.yml`, `.gitignore` (se preciso), `.docs/*`, `mobile/AGENTS.md`, `.adrs/0022-*`; app só se algo impedir o teste (com justificativa).

## Testes

Cada fatia roda `npm run test:e2e -- <arquivo>`; ao fim, a suíte inteira várias vezes seguidas para medir estabilidade.

## Riscos e rollback

Flakiness; tempo do CI (o export leva ~1 min); certificado de desenvolvimento ausente na máquina (o host não sobe em HTTPS). Rollback: remover `e2e/` e o job (nenhuma mudança no app).

## Critério de pronto

Suíte verde local repetidas vezes, `grep waitForTimeout` = 0, job `e2e` no CI, docs e ADR, commit e push.

## Perguntas abertas

As da spec §11, com as premissas acima.
