import AxeBuilder from '@axe-core/playwright';

import { AXE_EXCEPTIONS } from '../support/axe-exceptions';
import type { Page } from '@playwright/test';

import { expect, test } from '../support/fixtures';

/**
 * The main screens (spec 0023, R10), the heading that shows each one has rendered and, where a
 * part loads after the heading, what shows it has settled (axe must always see the same state).
 */
type AxeScreen = { id: string; path: string; heading: string; ready?: (page: Page) => Promise<void> };

const SCREENS: AxeScreen[] = [
  { id: 'inicio', path: '/home', heading: 'Séries' },
  { id: 'busca', path: '/search', heading: 'Buscar' },
  {
    id: 'detalhe',
    path: '/title/tmdb/movie/900001',
    heading: 'Farol de Areia',
    ready: (page) => expect(page.getByRole('button', { name: 'Marcar como assistido: Farol de Areia' })).toBeVisible(),
  },
  { id: 'acompanhamento', path: '/tracking', heading: 'Registrar e histórico' },
  { id: 'minha-lista', path: '/lists', heading: 'Minha Lista' },
  {
    id: 'perfil',
    path: '/profile',
    heading: 'Perfil',
    ready: (page) => expect(page.getByRole('link', { name: /^Conquistas\s*\d+ de \d+$/ })).toBeVisible(),
  },
  { id: 'configuracoes', path: '/settings', heading: 'Configurações' },
  { id: 'conta-e-dados', path: '/account', heading: 'Conta e dados' },
  { id: 'pessoas-bloqueadas', path: '/blocked-people', heading: 'Pessoas bloqueadas' },
  { id: 'amigos', path: '/social', heading: 'Amigos' },
  {
    id: 'notificacoes',
    path: '/notifications',
    heading: 'Notificações',
    ready: (page) => expect(page.getByRole('switch').first()).toBeVisible(),
  },
  {
    id: 'conquistas',
    path: '/gamification',
    heading: 'Conquistas',
    ready: (page) => expect(page.getByRole('switch').first()).toBeVisible(),
  },
];

const BLOCKING = new Set(['serious', 'critical']);

test.describe('acessibilidade (R10)', () => {
  for (const screen of SCREENS) {
    test(`${screen.id}: sem violação serious ou critical do axe`, async ({ page, openAs }, testInfo) => {
      await openAs(screen.path);
      await expect(page.getByRole('heading', { name: screen.heading, exact: true }).first()).toBeVisible();
      await expect(page).toHaveTitle(`${screen.heading} | Reelix`);
      // Sections load on their own; check the settled screen, not its skeletons (whose loading
      // labels are announced as "Carregando ..." or "Preparando ...").
      await expect(page.locator('[aria-label^="Carregando"], [aria-label^="Preparando"]')).toHaveCount(0);
      await screen.ready?.(page);

      const results = await new AxeBuilder({ page }).analyze();
      await testInfo.attach(`${screen.id}.png`, { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });

      const serious = results.violations.filter((violation) => BLOCKING.has(violation.impact ?? ''));
      const stale = AXE_EXCEPTIONS
        .filter((item) => item.screen === screen.id && !serious.some((violation) => violation.id === item.rule))
        .map((item) => item.rule);
      const blocking = serious
        .filter((violation) => !AXE_EXCEPTIONS.some((item) => item.rule === violation.id && item.screen === screen.id))
        .map((violation) => ({
          rule: violation.id,
          impact: violation.impact,
          help: violation.help,
          targets: violation.nodes.slice(0, 5).map((node) => node.target.join(' ')),
        }));
      expect(blocking, `axe em ${screen.path}`).toEqual([]);
      expect(stale, `exceções obsoletas em ${screen.id}: remova de support/axe-exceptions.ts`).toEqual([]);
    });
  }

  test('inicio carregando: o esqueleto também passa no axe', async ({ page, openAs }) => {
    let release!: () => void;
    const held = new Promise<void>((resolve) => { release = resolve; });
    // Holds the Home sections' requests so the skeletons stay on screen while axe runs.
    await page.route('**/api/v1/**', async (route) => {
      // The account (read first by the app) and the onboarding pass; the Home sections are held.
      if (/\/(onboarding|auth\/me)/.test(route.request().url())) return route.continue();
      await held;
      await route.continue();
    });
    await openAs('/home');
    await expect(page.locator('[aria-label^="Carregando"]').first()).toBeVisible();

    const results = await new AxeBuilder({ page }).analyze();
    release();

    const blocking = results.violations
      .filter((violation) => BLOCKING.has(violation.impact ?? ''))
      .map((violation) => ({ rule: violation.id, targets: violation.nodes.slice(0, 5).map((node) => node.target.join(' ')) }));
    expect(blocking, 'axe na Início carregando').toEqual([]);
  });
});
