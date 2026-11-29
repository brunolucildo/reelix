import { Api, expect, test } from '../support/fixtures';
import { newUser } from '../support/session';

test.describe('erro e isolamento (R9)', () => {
  test('com a API fora do ar a Home avisa e "Tentar novamente" recarrega quando ela volta', async ({ page, openAs }) => {
    await page.route('**/api/v1/**', (route) => route.abort('connectionrefused'));
    await openAs('/home');

    await expect(page.getByText('Não deu para abrir o Início. Verifique a conexão e tente de novo.')).toBeVisible();
    // The inline error and the toast are both announced as alerts.
    await expect(page.getByRole('alert')).toHaveCount(2);
    const retry = page.getByRole('button', { name: 'Tentar novamente' });
    await expect(retry).toBeVisible();

    await page.unroute('**/api/v1/**');
    await retry.click();

    await expect(page.getByText('Em alta').first()).toBeVisible();
    await expect(retry).toHaveCount(0);
  });

  test('outra conta não vê o histórico, as listas nem os favoritos de quem registrou', async ({ page, request, api, openAs }) => {
    const movie = await api.titleId('movie', 900001);
    await api.send('PUT', `/api/v1/tracking/movies/${movie}`, { watchedAt: null });
    await api.send('PUT', `/api/v1/favorites/${movie}`, { contentType: 'movie' });
    await api.send('PUT', `/api/v1/watchlist/${movie}`, { contentType: 'movie' });
    await api.send('POST', '/api/v1/lists', { name: 'Só da Ana', description: null });
    const own = await api.get<{ totalCount: number }>('/api/v1/favorites?page=1&pageSize=20');
    expect(own.totalCount).toBe(1);

    const other = newUser();
    await new Api(request, other).completeOnboarding();

    await openAs('/tracking', other);
    await expect(page.getByText('Você ainda não registrou visualizações.')).toBeVisible();
    await expect(page.getByText(/Farol de Areia/)).toHaveCount(0);

    await page.goto('/lists?section=favorites');
    await expect(page.getByText('Nenhum favorito ainda')).toBeVisible();
    await page.getByRole('tab', { name: 'Quero assistir' }).click();
    await expect(page.getByText('Nada guardado para assistir')).toBeVisible();
    await page.getByRole('tab', { name: 'Listas' }).click();
    await expect(page.getByText('Nenhuma lista ainda')).toBeVisible();
    await expect(page.getByText('Só da Ana')).toHaveCount(0);
  });
});
