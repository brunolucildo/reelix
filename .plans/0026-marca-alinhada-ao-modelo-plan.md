# Plano — Marca alinhada ao modelo

- **Status:** concluído (2026-11-29)
- **Slug:** 0026-marca-alinhada-ao-modelo
- **Spec:** `.specs/0026-marca-alinhada-ao-modelo.md`
- **Data:** 2026-11-29

## Contexto, objetivo e não-objetivos

Os da spec. Linha de base: R rosa em Sora, kit gerado por `generate-brand-assets.mjs`.

## Decisões e premissas

- Símbolo aprovado pelo usuário na prévia `.docs/design/brand-proposta-0026.png` (rascunho em `.docs/design/brand-0026/symbol-draft.py`).
- `error` vira rosa `#FF7AA8` (o coral ficou a 12° do novo vermelho). `#B91C1C` só no gradiente do kit.
- `expo install` não alcança o proxy neste ambiente: a fonte foi instalada com `npm install @expo-google-fonts/plus-jakarta-sans@^0.4.2` (mesma faixa da Sora; não depende da versão do SDK).
- Logo vertical com o símbolo a 80% para não encostar no wordmark; ícones com o R a ~60% do lado.

## Fatias

1. Gerador: novo símbolo, logos, ícones, favicon, splash, estado vazio, paleta; PNGs.
2. Tokens (paleta, fonte), `tokens:sync` e `tokens:check`; `app.json`; avatares e `brand-preview.html` com as cores novas.
3. Recaptura das 21 telas, docs, ADR 0023, gates.

## Testes

`tokens:check`, lint, tsc, Jest (96), `design:audit`, E2E (27), revisão visual das capturas e das peças geradas.

## Riscos e rollback

Textos mais largos em Plus Jakarta Sans (capturas revisadas, sem corte nos exemplos conferidos); rollback é reverter o commit (e `npm install` da Sora).
