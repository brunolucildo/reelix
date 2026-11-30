import AxeBuilder from '@axe-core/playwright';

import { expect, test } from '../support/fixtures';

const UNKNOWN_ACCOUNT = '5d0c3f58-2f2c-4a64-9a43-0e7f4a3a9a11';

test.describe('links para título e perfil (spec 0029)', () => {
  test('o endereço de um título abre o título', async ({ page, openAs }) => {
    await openAs('/title/tmdb/movie/900001');

    await expect(page.getByRole('heading', { name: 'Farol de Areia' })).toBeVisible();
  });

  test('um título com endereço inválido mostra o aviso, sem quebrar', async ({ page, openAs }) => {
    await openAs('/title/xyz/movie/1');

    await expect(page.getByText('Este endereço não leva a um título')).toBeVisible();
  });

  test('um perfil inexistente mostra "Perfil indisponível", sem tentar de novo, e leva ao Social', async ({ page, openAs }) => {
    await openAs(`/social-profile/${UNKNOWN_ACCOUNT}`);

    await expect(page.getByRole('heading', { name: 'Perfil indisponível' })).toBeVisible();
    await expect(page.getByText('Este perfil não está disponível.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Tentar novamente' })).toHaveCount(0);

    const results = await new AxeBuilder({ page }).analyze();
    expect(results.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([]);

    await page.getByRole('button', { name: 'Ir para o Social' }).click();
    await expect(page.getByRole('heading', { name: 'Amigos' })).toBeVisible();
  });

  test('o link do próprio perfil abre a aba Perfil', async ({ page, openAs, api }) => {
    const accountId = await api.accountId();

    await openAs(`/social-profile/${accountId}`);

    await expect(page).toHaveURL(/\/profile$/);
    await expect(page.getByRole('heading', { name: 'Perfil', exact: true })).toBeVisible();
  });

  test('um endereço sem rota mostra a página não encontrada', async ({ page, openAs }) => {
    await openAs('/link-invalido');

    await expect(page.getByRole('heading', { name: 'Página não encontrada' })).toBeVisible();
  });
});

test.describe('convidar amigos (spec 0029)', () => {
  test('o convite com o perfil privado avisa e leva à edição do perfil', async ({ page, openAs, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await openAs('/social');

    await page.getByRole('button', { name: 'Convidar amigos' }).click();
    await expect(page.getByText('Seu perfil está privado', { exact: true })).toBeVisible();
    await page.getByRole('button', { name: 'Editar perfil' }).click();

    await expect(page.getByRole('heading', { name: 'Perfil e privacidade' })).toBeVisible();
  });
});
