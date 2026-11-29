import { expect, injectSession, test } from '../support/fixtures';
import { apiOrigin } from '../support/env';
import { newUser, signToken } from '../support/session';

test.describe('sessão injetada (R3)', () => {
  test('abre a Home autenticada sem renovar a sessão no Supabase', async ({ page, openAs, authCalls }) => {
    await openAs('/home');

    await expect(page.getByRole('tab', { name: /Início/ })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Séries', exact: true })).toBeVisible();
    expect(authCalls).toEqual([]);
  });

  test('com um segredo diferente a API recusa e o app volta à entrada', async ({ page, request }) => {
    const forged = newUser('another-secret-that-the-api-does-not-know');
    const response = await request.get(`${apiOrigin}/api/v1/auth/me`, {
      headers: { Authorization: `Bearer ${signToken(forged.sub, 'another-secret-that-the-api-does-not-know')}` },
    });
    expect(response.status()).toBe(401);

    await injectSession(page, forged);
    await page.goto('/home');

    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
  });
});
