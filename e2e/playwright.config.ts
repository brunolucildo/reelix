import { defineConfig, devices } from '@playwright/test';

import { adminKey, apiOrigin, appEnv, jwtSecret, supabaseUrl, webOrigin, webPort } from './support/env';

const isCI = Boolean(process.env.CI);

/**
 * E2E suite of the Reelix app (spec 0023): the real API (backend/Reelix.E2EHost, PostgreSQL in a
 * container, stub catalog, HTTPS with the .NET development certificate) and the production web
 * build of the app served by `expo serve`. Only Chromium, portrait.
 */
export default defineConfig({
  testDir: './tests',
  fullyParallel: true,
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  workers: isCI ? 2 : undefined,
  timeout: 60_000,
  expect: { timeout: 15_000 },
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: webOrigin,
    ...devices['Desktop Chrome'],
    viewport: { width: 390, height: 844 },
    locale: 'pt-BR',
    timezoneId: 'America/Sao_Paulo',
    reducedMotion: 'reduce',
    trace: 'retain-on-failure',
    video: 'retain-on-failure',
    screenshot: 'only-on-failure',
    // The E2E host uses the self-signed .NET development certificate.
    ignoreHTTPSErrors: true,
  },
  projects: [{ name: 'chromium' }],
  webServer: [
    {
      command: `dotnet run --project backend/Reelix.E2EHost --configuration Release -- --urls ${apiOrigin}`,
      cwd: '..',
      url: `${apiOrigin}/e2e/ready`,
      ignoreHTTPSErrors: true,
      timeout: 240_000,
      reuseExistingServer: !isCI,
      stdout: 'ignore',
      stderr: 'pipe',
      env: {
        Supabase__Url: supabaseUrl,
        Supabase__JwtSecret: jwtSecret ?? '',
        Admin__ApiKey: adminKey,
        E2E__AllowedOrigin: webOrigin,
      },
    },
    {
      // The Metro development server ran out of memory after a few dozen page loads, and the
      // development export names every route chunk with the same hash (two `_layout` chunks
      // overwrite each other), so the suite builds the app once, as in production, and serves it.
      command: `npx expo export -p web --output-dir ../e2e/.web-build && npx expo serve ../e2e/.web-build --port ${webPort}`,
      cwd: '../mobile',
      url: webOrigin,
      timeout: 300_000,
      reuseExistingServer: !isCI,
      stdout: 'ignore',
      stderr: 'pipe',
      env: { CI: '1', ...appEnv },
    },
  ],
});

