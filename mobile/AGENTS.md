This is an Expo/React Native mobile application. Prioritize mobile-first patterns, performance, and cross-platform compatibility.

## Expo has changed — do not trust your training data

Expo ships breaking changes every SDK release. APIs you remember are likely renamed, moved, or removed. Before writing any code that touches an Expo, EAS, or React Native API:

1. Read the major version of the `expo` package in `package.json`.
2. Fetch the matching versioned docs: `https://docs.expo.dev/versions/v<major>.0.0/`
3. For anything else, fetch https://docs.expo.dev/llms.txt — an index of all Expo docs with corrections to common LLM misconceptions. Follow its links to the specific page you need; never answer from memory.

## Commands

Use `bunx` instead of `npx` if the project uses bun (`bun.lock` present).

```bash
npx expo install <package>  # ALWAYS use instead of npm/yarn/pnpm/bun add — resolves SDK-compatible versions
npx expo start              # start the dev server
npx expo lint               # lint
npx tsc --noEmit            # typecheck
npx expo-doctor             # diagnose dependency and config issues
npx expo install --fix      # fix incompatible package versions
```

Run lint, typecheck and `npm test` before declaring any task done; only claim tests passed after running them (see `../.docs/QA.md`).

```bash
npm test                    # Jest + React Native Testing Library, no network, no .env
npm run test:coverage       # same, with the coverage floor of jest.config.js (CI runs this)
```

## Tests (spec 0022)

- Put `*.test.ts(x)` next to the code under `src/`. **Never under `src/app/`** (every file there becomes a route); screen tests live in `src/__tests__/screens/` and import the screen from `@/app/...`.
- Render with `renderWithProviders` / `renderHookWithProviders` (`src/test-utils/render.tsx`): fresh QueryClient, real toast and auth providers, fake Supabase session.
- Network: register answers with `onRequest(method, path, response)` from `src/test-utils/fake-fetch.ts`; an unregistered request fails the test. Assert what was sent with `sentRequests()`.
- Query by role, label and text; add a `testID` (`<feature>-<element>`) only when nothing accessible names the element, and say why in the test.
- API errors are asserted in the toast (`errorToastText()`), field validation inline.
- React Query only re-renders for fields read during render: in `renderHook`, read the fields the test asserts inside the callback.
- No snapshots, no private styles, no render counts. Details: `../.docs/TESTING.md` §7.3.

## Navigation & Routing

- Use **Expo Router** for all navigation. Routes live in `src/app/` — every file there is a screen, `_layout.tsx` files define navigators. Keep non-route code (components, hooks, utils) outside `src/app/`.
- Import `Link`, `router`, and `useLocalSearchParams` from `expo-router`.
- Docs: https://docs.expo.dev/router/introduction.md

## Building with EAS

Use EAS to build, sign, and submit the app in the cloud (`eas build`, `eas submit`) and to ship over-the-air updates (`eas update`) — no local Xcode or Android Studio required. Run EAS CLI as `bunx eas-cli <command>` in Bun projects, or `npx eas-cli@latest <command>` otherwise; substitute that for bare `eas` in docs examples.
Docs: https://docs.expo.dev/eas/index.md

## Reelix UI standards (mandatory)

Before creating or changing any screen, read `../.docs/DESIGN.md` and `../.docs/DESIGN_SYSTEM.md` (and `../.docs/DEVELOPMENT.md` §2.3 for how mobile code is organized). The repository-wide guide is `../.docs/AGENTS.md`. In short:

- API, network, loading, and save errors use the toast in `src/providers/toast-provider.tsx` (`useToast().showError` or `useErrorToast`). Never render them inline.
- Field validation, selection limits, and success messages stay inline.
- Use only tokens from `src/theme/tokens.ts`. Do not hard-code colors, sizes, or spacing (`npm run lint` enforces it; `npm run tokens:check` validates the tokens).
- Build screens from the primitives in `src/components/ui` (`Text`, `Screen`, `Button`, `Input`, `Card`, `Switch`, `SegmentedControl`, `ConfirmDialog`...). Text fields use `Input` (password fields pass `secureTextEntry` for the Mostrar/Ocultar toggle); auth forms use the `AuthInput` adapter over it.
- Touch targets must be at least 44 px and need accessibility labels. User-facing copy is pt-BR.
- Do not use fake data or simulate modules that are not implemented.
- Update `../.docs/design/wireframes/reelix-visual-wireframes.html` whenever a screen changes.
- Do not make network calls or `useQuery`/`useMutation` directly in screens, and do not add another HTTP client: follow `../.docs/DEVELOPMENT.md` §2.3.

## Rules

- If `ios/` and `android/` directories do not exist, they are generated (Continuous Native Generation). Never create or edit them by hand — configure native behavior in `app.json` and config plugins.
- Expo Go only includes its bundled native modules. After adding a library with native code, the app needs a development build: `npx expo run:ios|android` locally, or `eas build --profile development`.
- Prefer recommended Expo modules over third-party libraries, and check your available skills before adding dependencies. Docs: https://docs.expo.dev/versions/latest/index.md
