import { expect, test } from '../support/fixtures';

test.describe('busca e acompanhamento (R5)', () => {
  test('busca "e2e", abre um filme, marca como assistido e o vê no histórico', async ({ page, openAs }) => {
    await openAs('/search');

    await page.getByRole('tab', { name: 'Filmes' }).click();
    await page.getByLabel('Nome do filme').fill('e2e');
    await page.getByRole('button', { name: 'Buscar', exact: true }).click();
    await expect(page.getByRole('link', { name: /^Farol de Areia/ })).toBeVisible();
    await expect(page.getByRole('link', { name: /^Órbita Lenta/ })).toBeVisible();

    await page.getByRole('tab', { name: 'Séries' }).click();
    await page.getByLabel('Nome da série').fill('e2e');
    await page.getByRole('button', { name: 'Buscar', exact: true }).click();
    await expect(page.getByRole('link', { name: /^Cidade Submersa/ })).toBeVisible();

    await page.getByRole('tab', { name: 'Filmes' }).click();
    await page.getByLabel('Nome do filme').fill('e2e');
    await page.getByRole('button', { name: 'Buscar', exact: true }).click();
    await page.getByRole('link', { name: /^Farol de Areia/ }).click();

    await expect(page.getByRole('heading', { name: 'Farol de Areia' })).toBeVisible();
    await page.getByRole('button', { name: 'Marcar Farol de Areia como assistido' }).click();
    await expect(page.getByRole('button', { name: 'Farol de Areia está marcado como assistido. Desmarcar' })).toBeVisible();

    await page.goto('/tracking');
    await expect(page.getByRole('link', { name: /^Farol de Areia, visto em/ })).toBeVisible();
  });
});
