# 0023 — Marca alinhada ao modelo: símbolo, paleta e Plus Jakarta Sans

- **Status:** aceito
- **Data:** 2026-11-29
- **Origem:** spec `0026` (`.specs/0026-marca-alinhada-ao-modelo.md`) e plano `.plans/0026-marca-alinhada-ao-modelo-plan.md`; substitui a escolha de Sora e da paleta rosa da `0019` (ADR 0016)

## Contexto

O kit de marca da `0019` seguiu o modelo (`.docs/design/visual_identity.png`) de longe: o R ficou com formas grossas, a cor virou rosa (`#FF2D55`) e a fonte, Sora. O usuário avaliou que o logo não ficou parecido com o modelo e aprovou alinhar símbolo, cores e fonte (2026-11-29), depois de ver uma prévia do novo R lado a lado com o modelo e o atual.

## Decisão

1. **Símbolo redesenhado em SVG** e definido uma só vez em `scripts/generate-brand-assets.mjs`: fita de película que dobra num R em volta de um triângulo de play, com três furos de filme e gradiente. Todas as peças (logos, ícones, splash, estado vazio, favicon) saem dele; as versões de uma cor usam a mesma silhueta sem gradiente.
2. **Paleta do modelo nos tokens:** `brand` `#FF3B30`, `brandSecondary` `#FF6B5E`, `brandSurface` `#3B0F10`, `background` e `onBrand` `#0F0F10`; `surface`, `surfaceElevated`, `border` e `neutral` já eram os do modelo. O tom profundo `#B91C1C` só existe no gradiente do símbolo (kit de marca), não é token do app.
3. **`error` passa de coral (`#FF7A59`) para rosa (`#FF7AA8`):** o novo vermelho da marca ficou a 12° do coral, abaixo do mínimo de 20° do `tokens:check`. O rosa fica a 23,9° de `brand` e 25,6° de `brandSecondary`, longe do amarelo de `warning`, e continua acompanhado de texto.
4. **Plus Jakarta Sans** (`@expo-google-fonts/plus-jakarta-sans` `^0.4.2`, OFL) em cinco pesos no lugar da Sora (`@expo-google-fonts/sora`, removida), no app e no wordmark.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Só o símbolo | Menor impacto | O app continuaria rosa e em Sora, diferente do modelo | O usuário pediu cor e fonte também |
| Vetorizar o PNG do modelo automaticamente | Fiel pixel a pixel | Sai com ruído, textura e gradiente raster; não editável | O R foi traçado à mão e comparado à imagem |
| Manter `error` coral | Nenhuma mudança de cor de erro | Reprova o `tokens:check` (12°) | Distinção entre erro e marca é regra de acessibilidade do projeto |
| Erro laranja (`#FF9A3D`) | Passa o mínimo (25,6°) | Próximo do amarelo de `warning` (14°) | Erro e aviso ficariam parecidos |
| Manter Sora | Nenhuma dependência trocada | Diferente do modelo | Pedido do usuário |

## Consequências

- Positivas: o app tem a identidade do modelo; os pares de contraste passam (`onBrand`/`brand` 5,40:1; `brand`/`background` 5,40:1; `error` ≥ 5,85:1 nas superfícies).
- Negativas: o erro deixa de ser quente (rosa); as capturas das 21 telas mudam de uma vez; o gradiente não aparece abaixo de ~48 px (favicon usa uma cor); a geração dos PNGs ainda exige Chrome ou Edge (`CHROME_PATH`).
- Impacto em código, operação e time: `tokens.ts`, `design-tokens.json`, `_layout.tsx`, `app.json` (`#0F0F10`), `assets/brand/**`, `DESIGN.md`, `DESIGN_SYSTEM.md`, `ARCHITECTURE.md`; dependência de fonte trocada (lockfile via `npm`).
