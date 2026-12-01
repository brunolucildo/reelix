# Reelix brand assets

The identity follows the Reelix visual reference in [`.docs/design/visual_identity.png`](../../../.docs/design/visual_identity.png): a film-strip ribbon that folds into an `R` around a play triangle, a clean lowercase wordmark, and a dark cinematic palette (redrawn to match the reference in spec `0026`; the mark is defined once in `scripts/generate-brand-assets.mjs`). All illustrations are individual, editable SVG vectors; no SVG embeds raster images.

## Brand system

| Token | Value | Use |
| --- | --- | --- |
| Reelix red | `#FF3B30` | Primary mark, selected states, calls to action |
| Deep red | `#B91C1C` | Darker end of the mark gradient (brand kit only; not an app token) |
| Reelix coral | `#FF6B5E` | Secondary accents and highlights (`brandSecondary`) |
| Background | `#0F0F10` | Main app canvas |
| Surface | `#1A1A1E` | Cards and contained surfaces |
| Raised surface | `#2A2A2E` | Borders and elevated details |
| Text | `#FFFFFF` | Primary content and monochrome-on-dark logo |
| Neutral | `#E5E7EB` | Secondary icon and neutral artwork (`colors.neutral`) |
| Muted text | `#B8B8BD` | Supporting copy |

Plus Jakarta Sans is used for the wordmark and app typography. The app loads five weights (400 to 800, see `fontFamily` in `tokens.ts`); the SVG wordmarks use `PlusJakartaSans_700Bold` and `PlusJakartaSans_600SemiBold`, and PNG exports are rendered with those same bundled font files (`@expo-google-fonts/plus-jakarta-sans`). The table above is the brand palette; the full app palette (including `error`, `borderStrong`, `onBrand`) lives in `tokens.ts`.

## Asset catalog

### Logos — `logos/`

| File | Format and dimensions | Intended use |
| --- | --- | --- |
| `logo-horizontal.svg` / `.png` | SVG; PNG 800 × 240 | Full-color horizontal lockup on dark surfaces; PNG has transparency |
| `logo-vertical.svg` / `.png` | SVG; PNG 520 × 342 | Compact/splash lockup; PNG has transparency |
| `symbol.svg` / `.png` | SVG; PNG 512 × 512 | Isolated Reelix film-ribbon mark with its gradient (48 px and up); PNG has transparency. Empty states and full-screen errors |
| `symbol-red.svg` / `.png` | SVG; PNG 512 × 512 | One-color `#FF3B30` silhouette of the mark, for sizes below 48 px (the tab headers; spec 0033) |
| `logo-white.svg` / `.png` | SVG; PNG 800 × 240 | Single-color white lockup for dark surfaces |
| `logo-black.svg` / `.png` | SVG; PNG 800 × 240 | Single-color dark lockup for light surfaces |

### App icons — `app-icons/`

| File | Format and dimensions | Intended use |
| --- | --- | --- |
| `app-icon.svg` / `.png` | SVG; PNG 1024 × 1024 | Dark-background store and iOS app icon |
| `app-icon-light.svg` / `.png` | SVG; PNG 1024 × 1024 | Alternate red-background app icon |
| `adaptive-icon-foreground.svg` / `.png` | SVG; PNG 432 × 432 | Transparent Android adaptive foreground |
| `adaptive-icon-monochrome.svg` / `.png` | SVG; PNG 432 × 432 | Transparent Android themed-icon mask |
| `favicon.svg` / `.png` | SVG; PNG 48 × 48 | Web favicon |

The app icon includes its own background. Adaptive foreground and monochrome images are transparent and centered within the Android safe area. Do not use the store icon as the adaptive foreground.

Unused Expo starter PNGs under `assets/images/` and the `assets/expo.icon/` folder were removed by spec `0019` after confirming that no app code or configuration referenced them. The `brand/` assets above are the canonical identity files.

### Functional and supporting artwork

- `navigation-icons/`: 24 × 24 individually named navigation, playback, tracking, social, and utility icons. Their explicit red, pink, or neutral strokes are suitable for direct use as SVG components.
- `genre-icons/`: 48 × 48 individual genre illustrations with a shared stroke weight and the two brand accents.
- `badges/`: 96 × 108 individual achievement medallions with consistent borders, ribbons, and distinct center symbols.
- `ui/empty-state.svg` and `ui/splash-screen.svg`: editable concepts kept as a reserve. Empty states use `logos/symbol.svg` and the splash uses `logos/logo-vertical.png` (spec 0033).
- Navigation icons in use are registered in the app's `Icon` primitive; `calendar`, `filter`, `fire`, `pause`, `play` and `share` are kept as a reserve until a screen needs them. Genre icons are also kept as a reserve.
- `docs/palette.svg`: visual palette. `docs/design-tokens.json`: machine-readable tokens **generated** from `mobile/src/theme/tokens.ts` with the same names (`brand`, `brandSecondary`, `surfaceElevated`, `textPrimary`, ...). Do not edit it by hand: from `mobile/`, run `npm run tokens:sync` after changing `tokens.ts`; `npm run tokens:check` fails when they diverge and also checks WCAG contrast of the app's color pairs.
- `brand-preview.html`: gallery preview that loads the individual assets from this folder; it is not a sprite or replacement for the source files.

SVGs use ordinary paths and shapes, avoid filters and embedded images, and can be imported as components through the Expo SVG transformer and `react-native-svg` already configured in this app. Use each SVG file individually; PNG exports are provided where a platform image asset is required or useful.

## Regenerating PNG exports

The checked-in SVG files are the editable source of truth. From `mobile/`, run:

```powershell
npm run brand:generate
```

This exports the app icons, adaptive icons, favicon, and logo PNGs at the dimensions in the catalog using headless Chrome or Edge. On a machine with a non-standard browser location, set `CHROME_PATH` to its executable before running the command. No extra npm package is required.

The Expo app configuration points to the dark app icon, Android foreground and monochrome assets, the small web favicon, and the vertical splash logo. The authentication screen imports `logo-horizontal.svg` directly.

## Regenerating the assets

From `mobile/`: `npm run brand:generate` rewrites the SVGs and, with Chrome or Edge (`CHROME_PATH`), the PNGs. The stand-alone symbols use a 104-unit view box centered on the mark, because its round ends pass the 100 box and would be clipped. Full-color pieces (`symbol`, `logo-horizontal`, `logo-vertical`, the dark app icon, the adaptive foreground, the empty state and splash) use the gradient mark; one-color pieces (`logo-white`, `logo-black`, the light app icon, the Android monochrome mask and the 48 px favicon, `symbol-red`) use the same silhouette in a single color, so they stay legible without the gradient.
