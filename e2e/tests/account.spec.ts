import AxeBuilder from '@axe-core/playwright';

import { apiOrigin } from '../support/env';
import { Api, expect, injectSession, test } from '../support/fixtures';
import { newUser, storedSession } from '../support/session';

const TOKEN = '**/auth/v1/token?grant_type=password';

test.describe('conta e dados (spec 0027)', () => {
  test('exporta os dados em um arquivo JSON', async ({ page, openAs, api }) => {
    const accountId = await api.accountId();
    await openAs('/account');

    const download = page.waitForEvent('download');
    await page.getByRole('button', { name: 'Exportar meus dados' }).click();
    const file = await download;

    expect(file.suggestedFilename()).toMatch(/^reelix-meus-dados-\d{4}-\d{2}-\d{2}\.json$/);
    const content = JSON.parse(await (await import('node:fs/promises')).readFile((await file.path())!, 'utf8'));
    expect(content.account.id).toBe(accountId);
    expect(Object.keys(content)).toEqual(expect.arrayContaining(['users', 'lists', 'tracking', 'ratings', 'social', 'notifications', 'gamification']));
    await expect(page.getByText('Seus dados foram exportados.')).toBeVisible();
  });

  test('a senha errada não agenda nada; a certa agenda, desativa a conta e dá para desistir', async ({ page, user, openAs, request }) => {
    let attempts = 0;
    await page.route(TOKEN, async (route) => {
      attempts += 1;
      if (attempts === 1) {
        await route.fulfill({
          status: 400,
          contentType: 'application/json',
          body: JSON.stringify({ code: 400, error_code: 'invalid_credentials', msg: 'Invalid login credentials' }),
        });
        return;
      }
      // The sign-in the app repeats right before the request: a session as fresh as a new login.
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(storedSession(user)) });
    });
    await openAs('/account');

    await page.getByRole('button', { name: 'Excluir minha conta' }).first().click();
    await expect(page.getByText(/Sua conta fica desativada por 14 dias/)).toBeVisible();
    await page.getByLabel('Sua senha', { exact: true }).fill('senha-errada');
    await page.getByRole('button', { name: 'Excluir minha conta' }).last().click();
    await expect(page.getByText('Senha incorreta.')).toBeVisible();

    await page.getByLabel('Sua senha', { exact: true }).fill('senha-certa');
    await page.getByRole('button', { name: 'Excluir minha conta' }).last().click();

    await expect(page.getByRole('heading', { name: /Sua conta será excluída em/ })).toBeVisible();
    await expect(page.getByRole('tab')).toHaveCount(0);
    await expect(page).toHaveTitle('Conta em exclusão | Reelix');
    const bearer = { Authorization: `Bearer ${user.accessToken}` };
    expect((await request.get(`${apiOrigin}/api/v1/tracking/history`, { headers: bearer })).status()).toBe(403);
    const me = await request.get(`${apiOrigin}/api/v1/auth/me`, { headers: bearer });
    expect((await me.json()).deletionScheduledFor).not.toBeNull();

    const results = await new AxeBuilder({ page }).analyze();
    expect(results.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([]);
    await test.info().attach('conta-em-exclusao.png', { body: await page.screenshot({ fullPage: true }), contentType: 'image/png' });

    await page.reload();
    await expect(page.getByRole('heading', { name: /Sua conta será excluída em/ })).toBeVisible();

    await page.getByRole('button', { name: 'Cancelar exclusão' }).click();
    await expect(page.getByRole('heading', { name: 'Séries', exact: true })).toBeVisible();
    expect((await request.get(`${apiOrigin}/api/v1/tracking/history`, { headers: bearer })).status()).toBe(200);
  });

  test('uma conta com exclusão agendada some para as outras e volta quando a exclusão é cancelada', async ({ page, browser, openAs, api, request }) => {
    const accountId = await api.accountId();
    const other = newUser();
    await new Api(request, other).completeOnboarding();
    await openAs('/edit-profile');
    await page.getByLabel('Nome de exibição').fill('Ana Desaparecida');
    await page.getByRole('switch', { name: /Perfil visível/ }).click();
    await page.getByRole('button', { name: 'Salvar perfil' }).click();
    await expect(page.getByText('Perfil salvo.')).toBeVisible();

    const otherPage = await (await browser.newContext({ viewport: { width: 390, height: 844 } })).newPage();
    await injectSession(otherPage, other);
    await otherPage.goto(`/social-profile/${accountId}`);
    await expect(otherPage.getByRole('heading', { name: 'Ana Desaparecida' })).toBeVisible();

    await api.send('POST', '/api/v1/account/deletion');
    await otherPage.reload();
    await expect(otherPage.getByRole('heading', { name: 'Perfil indisponível' })).toBeVisible();

    await api.send('POST', '/api/v1/account/deletion/cancel');
    await otherPage.reload();
    await expect(otherPage.getByRole('heading', { name: 'Ana Desaparecida' })).toBeVisible();
    await otherPage.context().close();
  });
});
