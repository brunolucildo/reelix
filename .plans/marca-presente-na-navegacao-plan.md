# Plano — Marca presente na navegação

- **Status:** concluído (2026-12-01)
- **Slug:** marca-presente-na-navegacao
- **Spec:** `.specs/0033-marca-presente-na-navegacao.md`
- **Data:** 2026-12-01

## Contexto

Depois da entrada, o nome e o logo do Reelix não aparecem. O cabeçalho das abas só tem o título. Os carregamentos de tela cheia são um spinner. O Expo Router esconde o splash no primeiro quadro (`expo-router/build/utils/splash.js`, `maybeHideSplashScreen` no `ExpoRoot`), porque o app não chama `preventAutoHideAsync`.

## Objetivo

A marca aparece em quatro tipos de lugar:

- o símbolo vermelho ao lado do título nas 5 abas;
- o logo vertical pulsando nos carregamentos de tela cheia, que continuam o splash;
- o símbolo nos erros de tela cheia e nos vazios de tela;
- o logo e a versão no fim do Perfil.

## Não-objetivos

- Redesenhar o kit.
- Mudar carregamentos inline.
- Mudar vazios de seção.
- Mexer nas telas empilhadas.
- Criar splash no web.

## Usuários e permissões

Não se aplica. A mudança é visual, sem dado nem permissão.

## Fluxos e estados

São os da spec, §5.

## Requisitos

São os R1 a R16 da spec. Todos os `Must` têm critério de aceite lá.

## Contratos de dados

Não se aplica. A versão vem de `Constants.expoConfig.version` (`app.json`), sem PII.

## Integrações

Nenhuma. Os assets são locais.

## Decisões e premissas

- **Decisão:** um primitivo `BrandMark` (`src/components/ui/brand-mark.tsx`) com quatro variantes. `symbol` é o gradiente. `symbolSmall` é o `symbol-red`. `vertical` é o logo do splash. `white` é o logo branco. Ele é decorativo por padrão e ganha um rótulo opcional.
- **Decisão:** tokens novos em `dimensions`: `headerSymbolSize` 28, `emptySymbolSize` 72, `splashLogoWidth` 220 (igual a `imageWidth` do `app.json`) e `splashLogoHeight` 144 (proporção 320×210 do SVG).
- **Decisão:** o splash é segurado com `SplashScreen.preventAutoHideAsync()` no escopo do módulo do `_layout`. Ele é escondido com `SplashScreen.hide()` quando a fonte resolve, com sucesso ou erro. O fade vem de `SplashScreen.setOptions({ duration: motion.duration.entrance, fade: true })`, e `fade` só tem efeito no iOS (`SplashScreen.types.d.ts`).
- **Decisão:** `EmptyState` troca a prop `illustration` por `brand`. `ui/empty-state.svg` sai de uso. O `empty` do `SectionState` ganha `brand?: boolean`.
- **Decisão:** o `LoadingState fullscreen` passa a ser um `View` acessível com `role="progressbar"` e rótulo, no padrão do `SectionState`, já que no web `aria-label` num `div` sem papel não é permitido. O spinner sai do modo de tela cheia.
- **Premissa:** com o splash segurado, o carregamento da fonte (rótulo escondido) nunca aparece no nativo. No web ele aparece por um instante, e o texto do logo pode cair na fonte do sistema até a Plus Jakarta Sans carregar.

## Abordagem

1. Gerar `symbol-red` com `brand:generate` (feito).
2. Criar os tokens e o `BrandMark`, com teste.
3. Ligar a marca no `ScreenHeader` (`brand`) das 5 abas, com teste.
4. Fazer o `LoadingState fullscreen` com o logo e o pulso, com teste de reduzir movimento.
5. No `_layout`: splash, erros com símbolo e teste da tela raiz (splash escondido no sucesso e no erro).
6. Passar `EmptyState`/`SectionState` para `brand` nos vazios da R11, com teste.
7. Criar o rodapé do Perfil, com teste.
8. Rodar os gates, fazer as recapturas possíveis e atualizar a documentação.

## Arquivos previstos

- `mobile/scripts/generate-brand-assets.mjs`, `mobile/assets/brand/logos/symbol-red.{svg,png}`
- `mobile/src/theme/tokens.ts`, `mobile/assets/brand/docs/design-tokens.json` (gerado)
- `mobile/src/components/ui/brand-mark.tsx`, `index.ts`, `loading-state.tsx`, `empty-state.tsx`
- `mobile/src/components/feedback/section-state.tsx`, `mobile/src/components/navigation/screen-header.tsx`
- `mobile/src/app/_layout.tsx`, as 5 abas e as telas e seções da R11
- `mobile/src/features/profile/components/profile-hub.tsx`
- `.docs/DESIGN.md`, `.docs/DESIGN_SYSTEM.md`, `mobile/assets/brand/README.md`

## Testes

- **Unitário (Jest + RNTL):** `BrandMark`, `ScreenHeader` com e sem marca, `LoadingState` (logo, rótulo, reduzir movimento), `EmptyState` e `SectionState` com marca, rodapé do Perfil e splash no `_layout`.
- **E2E:** a suíte existente. A troca de `illustration` não muda texto nem papel.
- **Manual:** abertura a frio no APK. Não dá para fazer neste ambiente e fica registrado como pendência.

## Riscos e rollback

- **Risco:** o splash preso. Mitigação: `hide()` nos dois caminhos e teste.
- **Risco:** o cabeçalho apertado. Mitigação: símbolo de 28 px na linha do título; `design:audit`.
- **Como reverter:** reverter o commit. Não há migração nem dado.

## Critério de pronto

- [ ] Os gates do mobile passam (`lint`, `tsc`, `test:coverage`, `tokens:check`, `design:audit`).
- [ ] O E2E passa, se o ambiente permitir.
- [ ] A documentação está atualizada.

## Perguntas abertas

Nenhuma bloqueante. As premissas estão na spec, §11.
