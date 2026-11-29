import { createHmac, randomUUID } from 'node:crypto';

import { jwtSecret, supabaseUrl } from './env';

export type TestUser = {
  /** Supabase subject: a new GUID per test, so tests never share an account. */
  sub: string;
  email: string;
  accessToken: string;
};

const base64Url = (value: string | Buffer) => Buffer.from(value).toString('base64url');

/** An HS256 token as Supabase issues it, signed with the run's secret (or another, to test rejection). */
export function signToken(sub: string, secret = jwtSecret, lifetimeSeconds = 24 * 60 * 60): string {
  const now = Math.floor(Date.now() / 1000);
  const header = base64Url(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
  const payload = base64Url(JSON.stringify({
    sub,
    iss: `${supabaseUrl}/auth/v1`,
    aud: 'authenticated',
    role: 'authenticated',
    iat: now,
    nbf: now - 60,
    exp: now + lifetimeSeconds,
  }));
  const signature = createHmac('sha256', secret).update(`${header}.${payload}`).digest('base64url');
  return `${header}.${payload}.${signature}`;
}

export function newUser(secret = jwtSecret): TestUser {
  const sub = randomUUID();
  return { sub, email: `e2e-${sub.slice(0, 8)}@example.invalid`, accessToken: signToken(sub, secret) };
}

/**
 * The value supabase-js keeps in localStorage['reelix-auth-session']. With `user`, a refresh
 * token and `expires_at` a day ahead it is used as-is, without a refresh or user request
 * (checked by the session test).
 */
export function storedSession(user: TestUser) {
  const expiresIn = 24 * 60 * 60;
  return {
    access_token: user.accessToken,
    refresh_token: `e2e-refresh-${user.sub}`,
    token_type: 'bearer',
    expires_in: expiresIn,
    expires_at: Math.floor(Date.now() / 1000) + expiresIn,
    user: {
      id: user.sub,
      aud: 'authenticated',
      role: 'authenticated',
      email: user.email,
      app_metadata: { provider: 'email' },
      user_metadata: {},
      created_at: '2030-01-01T00:00:00Z',
    },
  };
}
