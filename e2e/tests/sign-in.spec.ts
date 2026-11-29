import { expect, injectSession, test } from '../support/fixtures';
import { storedSession } from '../support/session';

const TOKEN = '**/auth/v1/token?grant_type=password';

test.describe('entrada pela tela (R11)', () => {
  test('com e-mail e senha aceitos pelo Supabase simulado o app entra na Home', async ({ page, user }) => {
    let body: unknown;
    // Registered after the `authCalls` fixture, so it answers first; nothing reaches a real Supabase.
    await page.route(TOKEN, async (route) => {
      body = route.request().postDataJSON();
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(storedSession(user)) });
    });
    await page.goto('/');

    await page.getByLabel('E-mail').fill(user.email);
    await page.getByLabel('Senha', { exact: true }).fill('senha-de-teste');
    await page.getByRole('button', { name: 'Entrar' }).click();

    await expect(page.getByRole('heading', { name: 'Séries', exact: true })).toBeVisible();
    await expect(page.getByRole('tab', { name: /Início/ })).toBeVisible();
    await expect(page).toHaveURL(/\/home$/);
    expect(body).toMatchObject({ email: user.email, password: 'senha-de-teste' });
  });

  test('com credenciais recusadas o app fica na entrada e avisa', async ({ page }) => {
    await page.route(TOKEN, (route) => route.fulfill({
      status: 400,
      contentType: 'application/json',
      body: JSON.stringify({ code: 400, error_code: 'invalid_credentials', msg: 'Invalid login credentials' }),
    }));
    await page.goto('/');

    await page.getByLabel('E-mail').fill('ninguem@example.invalid');
    await page.getByLabel('Senha', { exact: true }).fill('senha-errada');
    await page.getByRole('button', { name: 'Entrar' }).click();

    await expect(page.getByRole('alert').filter({ hasText: 'E-mail ou senha inválidos' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
    await expect(page.getByRole('tab', { name: /Início/ })).toHaveCount(0);
  });

  test('com uma sessão já salva, abrir a entrada leva à Home', async ({ page, user }) => {
    await injectSession(page, user);
    await page.goto('/');

    await expect(page.getByRole('heading', { name: 'Séries', exact: true })).toBeVisible();
    await expect(page).toHaveURL(/\/home$/);
  });
});
