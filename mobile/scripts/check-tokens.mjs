// Keeps `assets/brand/docs/design-tokens.json` in sync with `src/theme/tokens.ts` (the single source)
// and checks WCAG 2.x contrast for the color pairs the app relies on.
//
//   node scripts/check-tokens.mjs --sync   rewrites the JSON from tokens.ts
//   node scripts/check-tokens.mjs          fails (exit 1) on any divergence or contrast below target
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const tokensPath = resolve(root, 'src/theme/tokens.ts');
const jsonPath = resolve(root, 'assets/brand/docs/design-tokens.json');

async function loadTokens() {
  const source = readFileSync(tokensPath, 'utf8');
  const { outputText } = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2022 },
  });
  const url = `data:text/javascript;base64,${Buffer.from(outputText).toString('base64')}`;
  return import(url);
}

function buildJson(tokens) {
  const groups = Object.fromEntries(
    Object.entries(tokens)
      .filter(([, value]) => value !== null && typeof value === 'object')
      .sort(([a], [b]) => a.localeCompare(b)),
  );
  return {
    brand: 'Reelix',
    generatedFrom: 'mobile/src/theme/tokens.ts (npm run tokens:sync); do not edit by hand',
    ...groups,
  };
}

function diff(expected, actual, path = '') {
  if (typeof expected !== 'object' || expected === null || typeof actual !== 'object' || actual === null) {
    return JSON.stringify(expected) === JSON.stringify(actual) ? [] : [path || '(root)'];
  }
  const keys = new Set([...Object.keys(expected), ...Object.keys(actual)]);
  return [...keys].flatMap((key) => diff(expected[key], actual[key], path ? `${path}.${key}` : key));
}

function parseHex(hex) {
  const value = hex.replace('#', '');
  if (value.length !== 6) throw new Error(`Opaque 6-digit hex expected, got ${hex}`);
  return [0, 2, 4].map((index) => parseInt(value.slice(index, index + 2), 16) / 255);
}

function luminance(hex) {
  const [r, g, b] = parseHex(hex).map((channel) =>
    channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4,
  );
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(foreground, background) {
  const [light, dark] = [luminance(foreground), luminance(background)].sort((a, b) => b - a);
  return (light + 0.05) / (dark + 0.05);
}

function hue(hex) {
  const [r, g, b] = parseHex(hex);
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const delta = max - min;
  if (delta === 0) return 0;
  let value;
  if (max === r) value = ((g - b) / delta) % 6;
  else if (max === g) value = (b - r) / delta + 2;
  else value = (r - g) / delta + 4;
  return (value * 60 + 360) % 360;
}

function hueDistance(a, b) {
  const distance = Math.abs(hue(a) - hue(b));
  return Math.min(distance, 360 - distance);
}

const TEXT = 4.5;
const UI = 3;

function contrastPairs(colors, focusRing) {
  const surfaces = ['background', 'surface', 'surfaceElevated'];
  const pairs = [];
  for (const text of ['textPrimary', 'textSecondary']) {
    for (const surface of surfaces) pairs.push([text, surface, TEXT]);
  }
  pairs.push(['onBrand', 'brand', TEXT]);
  for (const tone of ['success', 'warning', 'info']) {
    for (const surface of ['background', 'surface']) pairs.push([tone, surface, TEXT]);
  }
  for (const surface of surfaces) pairs.push(['error', surface, TEXT]);
  pairs.push(['brandSecondary', 'brandSurface', TEXT]);
  for (const surface of ['surface', 'background']) {
    pairs.push(['borderStrong', surface, UI]);
    pairs.push(['focusRing', surface, UI]);
  }
  pairs.push(['brand', 'background', UI]);
  const resolve = (name) => (name === 'focusRing' ? focusRing.color : colors[name]);
  return pairs.map(([foreground, background, target]) => ({
    pair: `${foreground} / ${background}`,
    ratio: contrast(resolve(foreground), resolve(background)),
    target,
  }));
}

async function main() {
  const tokens = await loadTokens();
  const expected = buildJson(tokens);

  if (process.argv.includes('--sync')) {
    writeFileSync(jsonPath, `${JSON.stringify(expected, null, 2)}\n`);
    console.log(`design-tokens.json regenerated from ${tokensPath}`);
    return;
  }

  const failures = [];
  const actual = JSON.parse(readFileSync(jsonPath, 'utf8'));
  const divergent = diff(expected, actual);
  if (divergent.length > 0) {
    failures.push(`design-tokens.json diverges from tokens.ts (run npm run tokens:sync): ${divergent.join(', ')}`);
  }

  const { colors, focusRing } = tokens;
  if (colors.error.toUpperCase() === colors.brandSecondary.toUpperCase()) {
    failures.push('colors.error must differ from colors.brandSecondary');
  }
  for (const other of ['brandSecondary', 'brand']) {
    const distance = hueDistance(colors.error, colors[other]);
    console.log(`hue error / ${other}: ${distance.toFixed(1)}° (min 20°)`);
    if (distance < 20) failures.push(`hue distance error / ${other} is ${distance.toFixed(1)}° (< 20°)`);
  }

  console.log('\npair                                ratio   target  result');
  for (const { pair, ratio, target } of contrastPairs(colors, focusRing)) {
    const pass = ratio >= target;
    console.log(`${pair.padEnd(36)}${ratio.toFixed(2).padStart(5)}:1  ${String(target).padStart(3)}:1  ${pass ? 'pass' : 'FAIL'}`);
    if (!pass) failures.push(`contrast ${pair} is ${ratio.toFixed(2)}:1 (< ${target}:1)`);
  }

  if (failures.length > 0) {
    console.error(`\ntokens:check failed:\n- ${failures.join('\n- ')}`);
    process.exit(1);
  }
  console.log('\ntokens:check passed: JSON in sync and every pair meets its target.');
}

await main();
