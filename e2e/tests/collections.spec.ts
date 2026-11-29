import { expect, test } from '../support/fixtures';

const MOVIE = '/title/tmdb/movie/900002';
const row = /^Órbita Lenta, Filme/;

test.describe('coleções (R6)', () => {
  test('favorita, salva em Quero assistir e põe numa lista nova; remover desfaz', async ({ page, openAs }) => {
    await openAs(MOVIE);
    await expect(page.getByRole('heading', { name: 'Órbita Lenta' })).toBeVisible();

    await page.getByRole('checkbox', { name: 'Adicionar aos favoritos' }).click();
    // On web the toggle exposes its state through the label only (no aria-checked; QA.md debt 19).
    await expect(page.getByRole('checkbox', { name: 'Remover dos favoritos' })).toBeVisible();
    await page.getByRole('checkbox', { name: 'Adicionar a Quero assistir' }).click();
    await expect(page.getByRole('checkbox', { name: 'Remover de Quero assistir' })).toBeVisible();

    await page.getByRole('button', { name: 'Adicionar à minha lista' }).click();
    await page.getByLabel('Nome da nova lista').fill('Ficção para domingo');
    await page.getByRole('button', { name: 'Criar e adicionar' }).click();
    await expect(page.getByText(/Ficção para domingo/).first()).toBeVisible();

    await page.goto('/lists?section=favorites');
    await expect(page.getByRole('link', { name: row })).toBeVisible();
    await page.getByRole('tab', { name: 'Quero assistir' }).click();
    await expect(page.getByRole('link', { name: row })).toBeVisible();
    await page.getByRole('tab', { name: 'Listas' }).click();
    await expect(page.getByText('Ficção para domingo').first()).toBeVisible();
    await expect(page.getByRole('link', { name: row })).toBeVisible();

    await page.getByRole('tab', { name: 'Favoritos' }).click();
    await page.getByRole('button', { name: 'Remover Órbita Lenta de Favoritos' }).click();
    await page.getByRole('button', { name: 'Remover', exact: true }).click();
    await expect(page.getByRole('link', { name: row })).toHaveCount(0);
    await expect(page.getByText('Nenhum favorito ainda')).toBeVisible();

    await page.getByRole('tab', { name: 'Quero assistir' }).click();
    await page.getByRole('button', { name: 'Remover Órbita Lenta de Quero assistir' }).click();
    await page.getByRole('button', { name: 'Remover', exact: true }).click();
    await expect(page.getByRole('link', { name: row })).toHaveCount(0);
  });
});
