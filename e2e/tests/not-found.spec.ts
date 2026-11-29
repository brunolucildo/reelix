import AxeBuilder from '@axe-core/playwright';

import { expect, test } from '../support/fixtures';

test.describe('endereço não encontrado (spec 0025)', () => {
  test('sem sessão: mostra a página e leva à entrada', async ({ page }) => {
    await page.goto('/nao-existe');

    await expect(page.getByRole('heading', { name: 'Página não encontrada' })).toBeVisible();
    await expect(page).toHaveTitle('Página não encontrada | Reelix');
    await expect(page.getByText('Unmatched Route')).toHaveCount(0);
    await expect(page.getByRole('link', { name: /sitemap/i })).toHaveCount(0);

    const results = await new AxeBuilder({ page }).analyze();
    expect(results.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([]);

    await page.getByRole('button', { name: 'Ir para a entrada' }).click();
    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
  });

  for (const path of ['/nao-existe', '/(tabs)']) {
    test(`com sessão: ${path} mostra a página e leva ao Início`, async ({ page, openAs }) => {
      await openAs(path);

      await expect(page.getByRole('heading', { name: 'Página não encontrada' })).toBeVisible();
      await page.getByRole('button', { name: 'Ir para o Início' }).click();

      await expect(page).toHaveURL(/\/home$/);
      await expect(page.getByRole('heading', { name: 'Séries', exact: true })).toBeVisible();
    });
  }
});
