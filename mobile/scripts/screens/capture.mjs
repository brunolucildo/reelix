#!/usr/bin/env node
// Captures the screens on Expo web with a simulated session and API (spec 0020).
// Needs the Metro web server running with the capture variables (see .docs/QA.md) and
// Playwright available. Usage:
//   node scripts/screens/capture.mjs --label depois [--widths 375,768] [--states populated,loading,empty,error] [--only inicio,busca]
// Writes .docs/design/captures/<screen>/<label>-<width>.png for the populated state and
// <state>-<width>.png for the others.
import { mkdirSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { answer, ME, posterSvg } from './fixtures.mjs';
import { SCREENS } from './screens.mjs';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..', '..');
const option = (name, fallback) => {
  const index = process.argv.indexOf(`--${name}`);
  return index > 0 ? process.argv[index + 1] : fallback;
};
const label = option('label', 'depois');
const widths = option('widths', '375').split(',').map(Number);
const states = option('states', 'populated').split(',');
const only = option('only', null)?.split(',');
const base = option('base', 'http://localhost:8081');
const apiOrigin = option('api', 'http://localhost:5035');

const session = {
  access_token: 'capture-token',
  refresh_token: 'capture-refresh',
  token_type: 'bearer',
  expires_in: 31536000,
  expires_at: Math.floor(Date.now() / 1000) + 31536000,
  user: { id: ME, aud: 'authenticated', role: 'authenticated', email: 'ana@example.com', app_metadata: {}, user_metadata: {}, created_at: '2030-01-10T12:00:00Z' },
};

const browser = await chromium.launch();
const problems = [];
for (const screen of SCREENS.filter((item) => !only || only.includes(item.id))) {
  for (const state of states) {
    if (state !== 'populated' && !screen.states.includes(state)) continue;
    for (const width of widths) {
      const context = await browser.newContext({ viewport: { width, height: 812 }, reducedMotion: 'reduce' });
      const page = await context.newPage();
      if (screen.auth) {
        await page.addInitScript((value) => localStorage.setItem('reelix-auth-session', JSON.stringify(value)), session);
      }
      page.on('pageerror', (error) => problems.push(`${screen.id}/${state}: ${error.message}`));
      page.on('console', (message) => {
        if (message.type() === 'error' && !/Failed to load resource/.test(message.text())) problems.push(`${screen.id}/${state}: ${message.text().slice(0, 200)}`);
      });
      await page.route('https://capture.supabase.co/**', (route) => route.fulfill({ status: 200, contentType: 'application/json', body: '{}' }));
      await page.route('https://image.tmdb.org/**', (route) => {
        const file = new URL(route.request().url()).pathname.split('/').pop().replace(/\.svg$/, '');
        return route.fulfill({ status: 200, contentType: 'image/svg+xml', body: posterSvg(file) });
      });
      await page.route(`${apiOrigin}/**`, (route) => {
        const request = route.request();
        const url = new URL(request.url());
        let body = null;
        try { body = request.postDataJSON(); } catch { body = null; }
        const reply = answer({ method: request.method(), path: url.pathname, query: url.searchParams, body, state, screen: screen.id });
        if (reply.hang) return undefined;
        return route.fulfill({ status: reply.status, contentType: reply.contentType, body: JSON.stringify(reply.body) });
      });
      await page.goto(`${base}${screen.path}`);
      await page.waitForTimeout(state === 'loading' ? 2500 : 4500);
      const directory = join(root, '.docs', 'design', 'captures', screen.id);
      mkdirSync(directory, { recursive: true });
      const name = state === 'populated' ? `${label}-${width}` : `${state}-${width}`;
      await page.screenshot({ path: join(directory, `${name}.png`) });
      console.log(`${screen.id}/${name}`);
      await context.close();
    }
  }
}
await browser.close();
if (problems.length > 0) {
  console.log(`\n${problems.length} console problem(s):`);
  for (const problem of [...new Set(problems)]) console.log(`- ${problem}`);
}
