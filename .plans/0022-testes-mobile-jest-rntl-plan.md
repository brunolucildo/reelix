# Plano — Testes do mobile com Jest e React Native Testing Library

- **Status:** concluído (2026-11-29; 88 testes, piso de cobertura no CI)
- **Slug:** 0022-testes-mobile-jest-rntl
- **Spec:** `.specs/0022-testes-mobile-jest-rntl.md`
- **Data:** 2026-11-29

## Contexto

Linha de base de 2026-11-29: 0 testes no mobile; `lint`, `tsc` e `npm audit --audit-level=high` passam. Os nomes finais dos módulos vêm das specs `0017` a `0020`: `lib/http-client.ts`, `lib/api-error.ts`, `lib/query/create-query-client.ts`, `features/<módulo>/{api,hooks,components}`, `components/ui`, `providers/`.

## Objetivo

R1 a R11 da spec: runner, ambiente isolado, mocks e utilitários, testes de unidade, componentes, hooks e fluxos, piso de cobertura, CI e documentação.

## Não-objetivos

E2E (`0023`), testes nativos em dispositivo, snapshots, refatorar telas ou primitivos.

## Usuários e permissões

Sem mudança. Os testes usam só sessões fictícias.

## Fluxos e estados

Os da spec §5: vazio (EmptyState com ação), carregando (botão ocupado ignora toque), erro (toast, nunca inline), validação inline, cancelar confirmação sem requisição.

## Requisitos

R1 a R11 da spec.

## Contratos de dados

Nenhum novo. Os testes usam as respostas dos schemas zod existentes.

## Integrações

Nenhuma real: `fetch`, Supabase, router, linking, secure store e notificações são falsos.

## Decisões e premissas

- `fetch` falso com tabela de rotas, sem MSW (premissa da spec).
- `expo-router` mockado (router espião) em vez de `renderRouter`; navegação real no E2E.
- `ToastProvider` e `AuthProvider` reais no render.
- Resolver oficial do Reanimated 4 em vez de mock.
- `SessionExpiryListener` movido para `providers/` (mesmo código) para testar o 401 global.
- A doc do Expo (`docs.expo.dev`) não é alcançável neste ambiente (proxy); as versões vieram do `bundledNativeModules.json` do pacote `expo` (o que o `npx expo install` usa) e o `transformIgnorePatterns` vem do próprio preset do `jest-expo` 58, que diz espelhar a doc.
- Piso = medição arredondada para baixo.

## Abordagem (fatias)

1. Runner, ambiente, mocks, `fake-fetch`, `supabase-mock`, `render` e os unitários da R7.
2. Primitivos, `ToastProvider` e hooks de tracking e listas.
3. Telas: entrada e cadastro, 401 global, tracking, onboarding, listas.
4. Cobertura, piso, CI, docs, ADR.

## Arquivos previstos

`mobile/package.json`, `mobile/package-lock.json`, `mobile/jest.config.js`, `mobile/jest/*`, `mobile/tsconfig.json`, `mobile/src/test-utils/*`, `mobile/src/**/*.test.ts(x)`, `mobile/src/__tests__/screens/*`, `mobile/src/providers/session-expiry-listener.tsx`, `mobile/src/app/_layout.tsx`, `.github/workflows/ci.yml`, `.docs/*`, `mobile/AGENTS.md`, `.adrs/0021-*`.

## Testes

Cada fatia roda `npx jest <arquivos>`; ao fim, `npm run test:coverage -- --ci` cinco vezes seguidas para descartar intermitência, `lint`, `tsc`, `npm audit --audit-level=high` e `expo-doctor`.

## Riscos e rollback

Intermitência por tempo (mitigada com estados `busy: false` nas consultas e 3 s de espera assíncrona); piso baixo no início. Rollback: reverter os commits (nenhuma mudança de comportamento do app).

## Critério de pronto

`npm test` verde sem rede e sem `.env`; piso ativo; CI com o passo; docs e ADR; commit e push.

## Perguntas abertas

Nenhuma bloqueante; as da spec §11 seguem com as premissas acima.
