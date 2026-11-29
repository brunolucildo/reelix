import { type APIRequestContext, expect, type Page, test as base } from '@playwright/test';

import { apiOrigin } from './env';
import { newUser, storedSession, type TestUser } from './session';

export const SESSION_KEY = 'reelix-auth-session';

/** Calls the E2E API as a user (seeding and checks that the UI cannot do alone). */
export class Api {
  constructor(private readonly request: APIRequestContext, readonly user: TestUser) {}

  private headers() {
    return { Authorization: `Bearer ${this.user.accessToken}` };
  }

  async get<T>(path: string): Promise<T> {
    const response = await this.request.get(`${apiOrigin}${path}`, { headers: this.headers() });
    expect(response.ok(), `GET ${path} answered ${response.status()}`).toBeTruthy();
    return (await response.json()) as T;
  }

  async send(method: 'POST' | 'PUT' | 'DELETE', path: string, data?: unknown): Promise<void> {
    const response = await this.request.fetch(`${apiOrigin}${path}`, { method, data, headers: this.headers() });
    expect(response.ok(), `${method} ${path} answered ${response.status()}`).toBeTruthy();
  }

  /** The internal account id (the account is created on this first authenticated call). */
  async accountId(): Promise<string> {
    return (await this.get<{ id: string }>('/api/v1/auth/me')).id;
  }

  /** The internal id of a stub catalog title (the catalog stores it on first read). */
  async titleId(contentType: 'movie' | 'series', externalId: number): Promise<string> {
    return (await this.get<{ id: string }>(`/api/v1/catalog/tmdb/${contentType}/${externalId}?language=pt-BR`)).id;
  }

  /** Skips the onboarding, so the user lands on the Home. */
  async completeOnboarding(): Promise<void> {
    await this.send('POST', '/api/v1/onboarding/complete');
  }
}

type Fixtures = {
  /** Requests the app sent to Supabase Auth; only the local logout is allowed (spec 0023, R3/R8). */
  authCalls: string[];
  /** A new user per test, signed in through the stored session, with onboarding done. */
  user: TestUser;
  api: Api;
  /** Opens a route already signed in as `user`. */
  openAs: (path: string, user?: TestUser) => Promise<void>;
};

/**
 * Stores the session before the app's first script runs. Only once per tab: a later reload (after
 * signing out, for instance) must see what the app left in storage, not a fresh session.
 */
export async function injectSession(page: Page, user: TestUser): Promise<void> {
  await page.addInitScript(
    ([key, value]) => {
      if (window.sessionStorage.getItem('e2e-session-injected') === null) {
        window.localStorage.setItem(key, value);
        window.sessionStorage.setItem('e2e-session-injected', '1');
      }
    },
    [SESSION_KEY, JSON.stringify(storedSession(user))] as const,
  );
}

export const test = base.extend<Fixtures>({
  authCalls: [
    async ({ page }, use) => {
      const calls: string[] = [];
      await page.route('**/auth/v1/**', async (route) => {
        const url = new URL(route.request().url());
        calls.push(`${route.request().method()} ${url.pathname}`);
        if (url.pathname.endsWith('/auth/v1/logout')) {
          await route.fulfill({ status: 204 });
          return;
        }
        await route.fulfill({ status: 500, contentType: 'application/json', body: '{"error":"not simulated"}' });
      });
      await use(calls);
      const unexpected = calls.filter((call) => !call.endsWith('/auth/v1/logout'));
      expect(unexpected, 'the app called Supabase Auth').toEqual([]);
    },
    { auto: true },
  ],
  user: async ({ request }, use) => {
    const user = newUser();
    await new Api(request, user).completeOnboarding();
    await use(user);
  },
  api: async ({ request, user }, use) => {
    await use(new Api(request, user));
  },
  openAs: async ({ page, user }, use) => {
    await use(async (path, who = user) => {
      await injectSession(page, who);
      await page.goto(path);
    });
  },
});

export { expect };
