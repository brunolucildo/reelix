import AxeBuilder from '@axe-core/playwright';
import type { Page } from '@playwright/test';

import { Api, expect, injectSession, test } from '../support/fixtures';
import { adminKey, apiOrigin } from '../support/env';
import { newUser } from '../support/session';

const MOVIE_PATH = '/title/tmdb/movie/900001';

async function serious(page: Page) {
  const results = await new AxeBuilder({ page }).analyze();
  return results.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id);
}

test.describe('denunciar e bloquear (spec 0030)', () => {
  test('uma denúncia de comentário chega ao dono, que a oculta pela API e o comentário some', async ({ browser, api, request }) => {
    const movieId = await api.titleId('movie', 900001);
    await api.send('POST', `/api/v1/comments/movie/${movieId}`, {
      content: 'Comentário ofensivo de teste',
      containsSpoiler: false,
      audience: 'Public',
      requestAutomatedAnalysis: false,
    });
    const reporter = newUser();
    await new Api(request, reporter).completeOnboarding();
    const page = await (await browser.newContext({ viewport: { width: 390, height: 844 } })).newPage();
    await injectSession(page, reporter);
    await page.goto(MOVIE_PATH);
    await expect(page.getByText('Comentário ofensivo de teste')).toBeVisible();

    await page.getByRole('button', { name: 'Denunciar comentário' }).click();
    await expect(page.getByRole('button', { name: 'Enviar denúncia' })).toBeDisabled();
    expect(await serious(page)).toEqual([]);
    await page.getByRole('radio', { name: 'Spam ou propaganda' }).click();
    await page.getByRole('button', { name: 'Enviar denúncia' }).click();

    await expect(page.getByRole('button', { name: /Bloquear .* também/ })).toBeVisible();
    await page.getByRole('button', { name: 'Fechar', exact: true }).click();
    await expect(page.getByText('Comentário ofensivo de teste')).toBeVisible();

    const headers = { 'X-Admin-Key': adminKey };
    const open = await request.get(`${apiOrigin}/api/v1/admin/reports?status=open&pageSize=100`, { headers });
    expect(open.status()).toBe(200);
    const report = (await open.json()).items.find((item: { reporterAccountId: string }) => item.reporterAccountId !== null);
    const resolved = await request.post(`${apiOrigin}/api/v1/admin/reports/${report.id}/resolve`, { headers, data: { action: 'hide' } });
    expect(resolved.status()).toBe(200);

    await page.reload();
    await expect(page.getByText('Comentário ofensivo de teste')).toHaveCount(0);
    await page.context().close();
  });

  test('as rotas do dono não respondem sem a chave', async ({ request }) => {
    const response = await request.get(`${apiOrigin}/api/v1/admin/reports`);

    expect(response.status()).toBe(401);
  });

  test('bloquear pelo perfil esconde a pessoa, aparece em Pessoas bloqueadas e dá para desbloquear', async ({ page, openAs, api, browser, request }) => {
    const other = newUser();
    const otherApi = new Api(request, other);
    await otherApi.completeOnboarding();
    const otherId = await otherApi.accountId();
    await otherApi.send('PUT', '/api/v1/profile', {
      displayName: 'Pessoa Bloqueável',
      biography: null,
      profileIsPublic: true,
      favoritesArePublic: false,
      watchHistoryIsPublic: false,
      isDiscoverable: true,
    });

    await openAs(`/social-profile/${otherId}`);
    await expect(page.getByRole('heading', { name: 'Pessoa Bloqueável' })).toBeVisible();
    await page.getByRole('button', { name: 'Bloquear' }).click();
    await expect(page.getByText('Bloquear Pessoa Bloqueável?')).toBeVisible();
    await page.getByRole('button', { name: 'Bloquear', exact: true }).last().click();

    await expect(page.getByRole('heading', { name: 'Perfil indisponível' })).toBeVisible();
    const otherPage = await (await browser.newContext({ viewport: { width: 390, height: 844 } })).newPage();
    await injectSession(otherPage, other);
    await otherPage.goto(`/social-profile/${await api.accountId()}`);
    await expect(otherPage.getByRole('heading', { name: 'Perfil indisponível' })).toBeVisible();
    await otherPage.context().close();

    await page.goto('/settings');
    await page.getByRole('link', { name: 'Pessoas bloqueadas' }).click();
    await expect(page.getByRole('heading', { name: 'Pessoas bloqueadas' })).toBeVisible();
    await expect(page.getByText('Pessoa Bloqueável', { exact: true })).toBeVisible();
    expect(await serious(page)).toEqual([]);

    await page.getByRole('button', { name: 'Desbloquear Pessoa Bloqueável' }).click();
    await expect(page.getByText('Você não bloqueou ninguém.')).toBeVisible();
  });
});
