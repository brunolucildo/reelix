import { expect, test } from '../support/fixtures';

test.describe('switch no web (spec 0024, R4)', () => {
  test('alternar "Atividades sociais" muda aria-checked, é salvo e é um único controle focável', async ({ page, openAs }) => {
    await openAs('/notifications');
    const social = page.getByRole('switch', { name: /^Atividades sociais/ });
    await expect(social).toBeVisible();
    const before = (await social.getAttribute('aria-checked')) === 'true';

    await social.click();
    await expect(page.getByRole('switch', { name: /^Atividades sociais/, checked: !before })).toBeVisible();

    await page.reload();
    await expect(page.getByRole('switch', { name: /^Atividades sociais/, checked: !before })).toBeVisible();
    // Nothing focusable inside the row: the native <input> of React Native Web is gone.
    await expect(social.locator('input, [tabindex="0"]')).toHaveCount(0);
  });
});
