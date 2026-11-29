# 0021 — Testes do mobile com jest-expo, React Native Testing Library e rede falsa

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0022` (`.specs/0022-testes-mobile-jest-rntl.md`) e plano `.plans/0022-testes-mobile-jest-rntl-plan.md`; complementa o ADR 0008 (TanStack Query e zod) e o ADR 0020 (gates de teste do backend)

## Contexto

O app não tinha runner de teste: a verificação era `lint`, `tsc` e o roteiro manual. As refatorações `0017` a `0020` deixaram o `http-client`, os hooks por feature, os primitivos e os fluxos de tela estáveis o bastante para receber testes. Restrições: o app usa o `fetch` global; `services/supabase.ts` e `services/api-url.ts` lançam erro no import sem `EXPO_PUBLIC_*`; um `mobile/.env` local não pode influenciar o teste; o Expo SDK 58 exige Jest 30 e, com React 19, a RNTL 14 (o `react-test-renderer` saiu); nenhum teste pode depender de rede ou credencial.

## Decisão

1. **Runner:** `jest-expo` ~58.0.14 (versão do SDK, escolhida pelo `npx expo install`), Jest 30, `@testing-library/react-native` 14 e `@react-native/jest-preset` 0.88 (peer do `jest-expo`), todos `devDependencies`. Scripts `test`, `test:watch` e `test:coverage`.
2. **Ambiente fixo no `jest.config.js`**, antes de qualquer import: `EXPO_NO_DOTENV=1`, `EXPO_PUBLIC_*` fictícios, `TZ`. O resolver oficial do Reanimated 4 (`react-native-reanimated/jest/resolver`) carrega as implementações JS de Reanimated e Worklets.
3. **Rede falsa sem dependência:** um `fetch` falso com tabela de rotas (`src/test-utils/fake-fetch.ts`); rota não registrada reprova o teste. MSW fica como alternativa se a tabela crescer demais.
4. **Fronteiras mockadas globalmente:** Supabase (sessão controlável), `expo-router` (router espião; navegação real é do E2E), `expo-linking.createURL`, `expo-secure-store`, `expo-notifications` e `react-native-safe-area-context`. `ToastProvider` e `AuthProvider` são os reais.
5. **Convenções:** testes ao lado do código, telas em `src/__tests__/screens/` (nada em `src/app`); consultas por papel, rótulo e texto; `testID` só sem nome acessível.
6. **Piso de cobertura** no `coverageThreshold` (medição arredondada para baixo) e passo `npm run test:coverage -- --ci` no job `mobile`.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| MSW para a rede | Padrão de mercado, intercepta no nível de rede | Dependência nova; compatibilidade com o ambiente RN do Jest não provada; o app só usa `fetch` | A tabela de rotas cobre o caso com ~100 linhas e reprova chamada inesperada |
| `renderRouter` de `expo-router/testing-library` | Navegação e `Stack.Protected` reais | Exige montar a árvore de rotas por teste; mais lento e acoplado ao layout | Os testes afirmam para onde a tela manda (`mockRouter`); a navegação real fica no E2E (`0023`) |
| Vitest | Rápido | Sem preset para React Native/Expo | O Expo suporta `jest-expo` |
| Mock do `react-native-reanimated` (`mock.js`) | Simples | Esconde a animação real e não cobre Worklets | O resolver oficial roda o código JS de verdade |

## Consequências

- Positivas: `npm test` roda sem rede, `.env` ou credencial em ~6 s; regressão no `http-client`, nos primitivos e nos fluxos de entrada, tracking, listas e onboarding reprova o PR; o 401 global tem prova automática.
- Negativas: a cobertura começa baixa (27% de linhas) e o piso tem de subir com ela; o router é um espião, então navegação e guarda de rota só são provadas no E2E; o React Query re-renderiza só por campos lidos no render, o que os testes de hook precisam respeitar; o toast de erro é uma `View` com papel `alert` não acessível, e os testes o encontram pelo título.
- Impacto em código, operação e time: o `SessionExpiryListener` saiu de `app/_layout.tsx` para `providers/` (mesmo código) para poder ser testado; `tsconfig.json` declara `"types": ["jest"]`; o job `mobile` ganha o passo de testes e o artefato `coverage/`.
