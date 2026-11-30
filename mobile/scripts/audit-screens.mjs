#!/usr/bin/env node
// design:audit (spec 0020, R14/R21 and §10): checks the screen manifest against the routes, the
// captures of each screen and its data states, and the source greps of the spec. Prints one line
// per check and exits with 1 when any check fails. Run from mobile/: `npm run design:audit`.
import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

import { SCREENS } from './screens/screens.mjs';

const mobile = join(dirname(fileURLToPath(import.meta.url)), '..');
const src = join(mobile, 'src');
const captures = join(mobile, '..', '.docs', 'design', 'captures');
const WIDTHS = [375, 768];
const STATES = ['loading', 'empty', 'error'];

const failures = [];
const report = (ok, label, detail = '') => {
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${label}${detail ? `: ${detail}` : ''}`);
  if (!ok) failures.push(label);
};

function walk(dir) {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    return statSync(path).isDirectory() ? walk(path) : [path];
  });
}
const files = walk(src).filter((path) => /\.(tsx?|mjs)$/.test(path));
const read = (path) => readFileSync(path, 'utf8');
const rel = (path) => relative(mobile, path);
const inUi = (path) => rel(path).startsWith('src/components/ui/');
const inTheme = (path) => rel(path).startsWith('src/theme/');
const comment = /^\s*(\/\/|\*|\/\*)/;

/** Lines matching `pattern` (comments skipped) in the files `where` keeps. */
function grep(pattern, where = () => true) {
  const hits = [];
  for (const path of files.filter(where)) {
    read(path).split('\n').forEach((line, index) => {
      if (!comment.test(line) && pattern.test(line)) hits.push(`${rel(path)}:${index + 1}`);
    });
  }
  return hits;
}
const list = (hits) => (hits.length ? hits.slice(0, 5).join(', ') + (hits.length > 5 ? ', ...' : '') : '');

// 1. Manifest: one entry per route, unique ids, a reason for each skipped state.
const routes = walk(join(src, 'app')).filter((path) => path.endsWith('.tsx') && !path.endsWith('_layout.tsx') && !path.endsWith('+native-intent.tsx'));
const ids = SCREENS.map((screen) => screen.id);
report(new Set(ids).size === ids.length, 'manifesto sem ids repetidos');
report(SCREENS.length === routes.length, 'manifesto cobre todas as rotas', `${SCREENS.length} telas, ${routes.length} rotas`);
const unexplained = SCREENS.filter((screen) => screen.states.length < STATES.length && !screen.reason).map((screen) => screen.id);
report(unexplained.length === 0, 'estados ausentes justificados no manifesto', unexplained.join(', '));

// 2. Every route renders inside Screen (directly, via AuthScreen or via the feature component it renders).
const framed = (path, depth = 0) => {
  const text = read(path);
  if (/<(Screen|AuthScreen)\b/.test(text)) return true;
  if (depth > 1) return false;
  const imports = [...text.matchAll(/from '@\/(features\/[^']+)'/g)].map((match) => join(src, `${match[1]}.tsx`));
  return imports.some((file) => existsSync(file) && framed(file, depth + 1));
};
const unframed = routes.filter((path) => !framed(path)).map(rel);
report(unframed.length === 0, 'toda rota dentro de Screen', unframed.join(', '));

// 3. Captures: populated state at 375 and 768, and each applicable state at 375.
const missing = [];
for (const screen of SCREENS) {
  for (const width of WIDTHS) {
    if (!existsSync(join(captures, screen.id, `depois-${width}.png`))) missing.push(`${screen.id}/depois-${width}`);
  }
  for (const state of screen.states) {
    if (!existsSync(join(captures, screen.id, `${state}-375.png`))) missing.push(`${screen.id}/${state}-375`);
  }
}
report(missing.length === 0, 'capturas das telas e dos estados', list(missing));
const complete = SCREENS.filter((screen) => screen.states.every((state) => existsSync(join(captures, screen.id, `${state}-375.png`)))).length;
console.log(`     telas com todos os estados aplicáveis capturados: ${complete}/${SCREENS.length}`);

// 4. Source greps of spec 0020 §10.
const none = (label, hits) => report(hits.length === 0, label, list(hits));
none('sem Alert.alert', grep(/Alert\.alert/));
none('sem <TextInput fora de ui', grep(/<TextInput\b/, (path) => !inUi(path)));
none('sem <ActivityIndicator fora de ui', grep(/<ActivityIndicator\b/, (path) => !inUi(path)));
none('sem <Image fora de ui', grep(/<Image\b/, (path) => !inUi(path)));
none('sem "HTTP n" na interface', grep(/HTTP \$\{/));
none('sem rótulo eyebrow fora de ui e theme', grep(/eyebrow/, (path) => !inUi(path) && !inTheme(path)));
none('sem ponto médio em textos', grep(/·/));
none('sem cor hexadecimal fora de theme', grep(/['"]#[0-9a-fA-F]{3,8}['"]/, (path) => !inTheme(path) && !rel(path).includes('scripts/')));
none('sem fontSize numérico literal', grep(/fontSize:\s*\d/, (path) => !inTheme(path)));

// The three ScrollViews the design plan (§8) justifies: auth forms, the profile form (both via
// Screen) and the title detail.
const scrollViews = grep(/<ScrollView\b/, (path) => !inUi(path));
const allowedScroll = ['src/app/title/[provider]/[contentType]/[externalId].tsx'];
none('ScrollView fora de ui só nas exceções do plano', scrollViews.filter((hit) => !allowedScroll.some((file) => hit.startsWith(file))));
report(grep(/<(FlatList|SectionList)\b/).length >= 4, 'listas longas em FlatList/SectionList', `${grep(/<(FlatList|SectionList)\b/).length} usos`);

const atLeastOne = (label, hits) => report(hits.length > 0, label, `${hits.length} usos`);
atLeastOne('aviso de sair com alterações (usePreventRemove)', grep(/usePreventRemove\(/));
atLeastOne('números tabulares (fontVariant)', grep(/fontVariant/));
atLeastOne('EmptyState em uso fora de ui', grep(/<EmptyState\b|empty=\{/, (path) => !inUi(path)));
atLeastOne('ErrorState em uso fora de ui', grep(/<ErrorState\b|error=\{/, (path) => !inUi(path)));
atLeastOne('Skeleton em uso fora de ui', grep(/<Skeleton\b|<SectionState\b/, (path) => !inUi(path)));

console.log(failures.length ? `\n${failures.length} verificação(ões) falharam.` : '\nTodas as verificações passaram.');
process.exit(failures.length ? 1 : 0);
