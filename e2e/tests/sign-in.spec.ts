import { expect, test } from '../support/fixtures';
import { storedSession } from '../support/session';

const TOKEN = '**/auth/v1/token?grant_type=password';

test.describe('entrada pela tela (R11)', () => {
  test('com e-mail e senha aceitos pelo Supabase simulado o app entra na Home', async ({ page, user }) => {
    // Known defect found by this suite (QA.md, debt 18): on web, once the session exists the
    // protected stack navigates to `/(tabs)`, which no route matches, so the app shows "Unmatched
    // Route" instead of the Home (the session is saved; opening /home works). This test expects
    // the Home and is marked as failing until the app is fixed; then remove `test.fail`.
    test.fail(true, 'Login no web abre /(tabs) (Unmatched Route) em vez da Home; dívida 18 do QA.md');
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
});
