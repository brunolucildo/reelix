# 0022 — E2E com Playwright no build web de produção contra o host de E2E

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0023` (`.specs/0023-testes-e2e-playwright-expo-web.md`, R1 a R13) e plano `.plans/0023-testes-e2e-playwright-expo-web-plan.md`; usa o host do ADR 0020 (`backend/Reelix.E2EHost`) e complementa o ADR 0021 (Jest/RNTL)

## Contexto

Depois da `0021` (host de backend determinístico) e da `0022` (testes de unidade e componente do app), nada exercitava a jornada inteira: app, API, banco e autenticação juntos. A spec pede Playwright sobre o Expo web, sessão Supabase injetada sem tocar o Supabase real, catálogo do stub, axe nas telas principais e um job de CI, sem mudar o app nem o `app.json` para o teste passar. O app tem `web.output: "server"` e só aceita API HTTP em `__DEV__` (`src/services/api-url.ts`).

A primeira montagem usou `npx expo start --web` (Metro de desenvolvimento), como a hipótese do `TESTING.md` §7.4. Medido aqui: o processo cresce ~200 MB por carregamento de página e acabou a memória depois de algumas dezenas de páginas (com `--max-old-space-size=6144`). O export de desenvolvimento (`expo export -p web --dev`) também falhou: o `@expo/metro-config` dá a todos os chunks de rota o mesmo hash em modo dev, os dois `_layout` (raiz e abas) gravam no mesmo arquivo e o app quebra com "Requiring unknown module".

## Decisão

1. **Pacote `e2e/` próprio** (fora de `mobile/`, com `package-lock.json`): `@playwright/test` 1.63.0 (a versão do Chromium já disponível no ambiente e no cache do CI), `@axe-core/playwright` 4.14.0 (MPL-2.0) com `overrides` de `playwright-core` em 1.63.0, `typescript` 6.0.3 e `@types/node` 22. O app não ganha dependência.
2. **App como build web de produção:** o `webServer` roda `npx expo export -p web` com as `EXPO_PUBLIC_*` do E2E (`EXPO_NO_DOTENV=1`) e `npx expo serve` na porta 8087. É o que vai ao ar, sobe em cerca de um minuto, não precisa de aquecimento do Metro e não cresce com o uso.
3. **API em HTTPS local:** como o build de produção só aceita API HTTPS, o host de E2E escuta em `https://localhost:5135` com o certificado de desenvolvimento do .NET (`dotnet dev-certs https`). O navegador e as requisições dos testes usam `ignoreHTTPSErrors`; nada é instalado como confiável no sistema. O host não mudou: `--urls` já aceitava HTTPS.
4. **Sessão e Supabase no navegador:** a sessão do supabase-js vai para `localStorage['reelix-auth-session']` uma vez por aba, com JWT HS256 assinado pelo segredo aleatório da execução. Uma fixture automática intercepta `**/auth/v1/**`: só o logout local é aceito; qualquer outra chamada reprova o teste. O login pela tela responde `/auth/v1/token` no próprio teste. `EXPO_PUBLIC_SUPABASE_URL` aponta para o host de E2E, então o que escapar fica na máquina.
5. **Uma conta por teste** (`sub` aleatório, onboarding concluído pela API) e semeadura pela API real, sem SQL: os testes rodam em paralelo sem limpar dados.
6. **Acessibilidade com lista nomeada:** o axe roda em 10 telas e reprova violação serious ou critical fora de `e2e/support/axe-exceptions.ts`, onde cada exceção tem regra, tela, motivo e dono; uma exceção que não acontece mais também reprova.
7. **Achados ficam registrados, não contornados:** defeito do app encontrado pela suíte vira dívida no `QA.md` e, quando impede a asserção correta, o teste fica com `test.fail` e o motivo (login no web cai em `/(tabs)`, dívida 18).
8. **Job `e2e` no CI**, separado de `backend` e `mobile`: .NET 10 e Node 22, certificado de desenvolvimento, cache de `~/.cache/ms-playwright` pela versão do Playwright, `retries` 1 e 2 workers, relatório e resultados como artefato de 7 dias mesmo na falha, limite de 20 minutos.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Metro de desenvolvimento (`expo start --web`) | `__DEV__` ligado, API em HTTP, erros legíveis | Fica sem memória depois de algumas dezenas de páginas; o primeiro bundle demora minutos | Medido: a suíte não termina |
| Export de desenvolvimento (`expo export --dev`) + servidor próprio | Mantém `__DEV__` e a API em HTTP | Chunks de rota com o mesmo nome se sobrescrevem (bug do `@expo/metro-config` em modo dev) | O app não abre |
| Build de produção com API HTTP | Sem certificado | O app recusa API HTTP fora de `__DEV__`; mudar isso é mudar o app para o teste | Proibido pela spec |
| Mudar `app.json` (`asyncRoutes` ou `web.output`) | Contornaria o bug do export dev | Muda o app para o teste passar | Proibido pela spec |
| Playwright dentro de `mobile/` | Um `package.json` só | Dependências de teste de browser no app, `tsconfig` e Jest misturados | Separação mais simples de manter e de cachear |
| Supabase de desenvolvimento real no login | Prova o Supabase de verdade | Rede, cota, conta compartilhada e segredo no CI | A spec pede Supabase simulado |

## Consequências

- Positivas: a jornada app + API + banco roda a cada PR sem rede externa; regressões de navegação, sessão, contrato HTTP e acessibilidade no web aparecem no CI; o primeiro uso já achou três defeitos (dívidas 18 a 20).
- Negativas: o build de produção esconde avisos de desenvolvimento do React; o certificado de desenvolvimento precisa existir na máquina; a suíte prova o web, não o nativo; a lista de exceções do axe precisa de uma spec de correção para esvaziar.
- Impacto em código, operação e time: nova pasta `e2e/` com `npm run test:e2e`; job `e2e` no CI (incluir nas regras de proteção de `main` é decisão do dono do repositório); `TESTING.md` §7.4, `QA.md`, `AGENTS.md`, `DEVELOPMENT.md` §9 e `ARCHITECTURE.md` §3 descrevem como rodar; `e2e/.web-build/`, `playwright-report/` e `test-results/` ficam fora do Git.
