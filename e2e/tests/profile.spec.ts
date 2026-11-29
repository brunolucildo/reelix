import { Api, expect, injectSession, test } from '../support/fixtures';
import { newUser } from '../support/session';

test.describe('perfil e privacidade (R7)', () => {
  test('o nome aparece para outra conta só enquanto o perfil está visível', async ({ page, browser, openAs, api, request }) => {
    const accountId = await api.accountId();
    const other = newUser();
    await new Api(request, other).completeOnboarding();

    await openAs('/edit-profile');
    await page.getByLabel('Nome de exibição').fill('Ana Ponta a Ponta');
    await page.getByLabel('Biografia').fill('Série boa é série terminada.');
    await page.getByRole('switch', { name: /Perfil visível/ }).click();
    await page.getByRole('button', { name: 'Salvar perfil' }).click();
    await expect(page.getByText('Perfil salvo.')).toBeVisible();

    const otherPage = await (await browser.newContext({ viewport: { width: 390, height: 844 } })).newPage();
    await injectSession(otherPage, other);
    await otherPage.goto(`/social-profile/${accountId}`);
    await expect(otherPage.getByRole('heading', { name: 'Ana Ponta a Ponta' })).toBeVisible();

    await page.getByRole('switch', { name: /Perfil visível/ }).click();
    await page.getByRole('button', { name: 'Salvar perfil' }).click();
    await expect(page.getByText('Perfil salvo.')).toBeVisible();

    await otherPage.reload();
    await expect(otherPage.getByRole('heading', { name: 'Perfil indisponível' })).toBeVisible();
    await expect(otherPage.getByText('Ana Ponta a Ponta')).toHaveCount(0);
    await expect(otherPage.getByText('Série boa é série terminada.')).toHaveCount(0);
    await otherPage.context().close();
  });
});

test.describe('saída e rota protegida (R8)', () => {
  test('sair da conta volta à entrada, apaga a sessão e /home não mostra a Home', async ({ page, openAs, authCalls }) => {
    await openAs('/profile');

    await page.getByRole('button', { name: 'Sair da conta' }).click();
    await page.getByRole('button', { name: 'Sair da conta' }).last().click();

    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
    expect(await page.evaluate(() => window.localStorage.getItem('reelix-auth-session'))).toBeNull();
    expect(authCalls).toEqual(['POST /auth/v1/logout']);

    await page.goto('/home');
    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Início' })).toHaveCount(0);
  });

  test('sem sessão, /home não mostra conteúdo autenticado', async ({ page }) => {
    await page.goto('/home');

    await expect(page.getByRole('heading', { name: 'Suas histórias começam aqui.' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Continuar assistindo' })).toHaveCount(0);
  });
});
