/**
 * Replaces `@/services/supabase` in every test (see jest/setup.ts): no supabase-js, no storage,
 * no network. A test signs in with `signInTestUser`, signs out with `clearTestSession`, and
 * stubs auth calls through `supabase.auth.<method>.mockResolvedValueOnce(...)`.
 */
import type { Session } from '@supabase/supabase-js';

type Listener = (event: string, session: Session | null) => void;

let currentSession: Session | null = null;
const listeners = new Set<Listener>();

export const TEST_ACCESS_TOKEN = 'test-access-token';

export function testSession(userId = '00000000-0000-4000-8000-000000000001'): Session {
  return {
    access_token: TEST_ACCESS_TOKEN,
    refresh_token: 'test-refresh-token',
    token_type: 'bearer',
    expires_in: 3600,
    expires_at: Math.floor(Date.now() / 1000) + 3600,
    user: {
      id: userId,
      aud: 'authenticated',
      role: 'authenticated',
      email: 'ana@example.com',
      app_metadata: {},
      user_metadata: {},
      created_at: '2030-01-10T12:00:00Z',
    },
  } as Session;
}

function emit(event: string) {
  listeners.forEach((listener) => listener(event, currentSession));
}

export function signInTestUser(session: Session = testSession()): Session {
  currentSession = session;
  emit('SIGNED_IN');
  return session;
}

export function clearTestSession(): void {
  currentSession = null;
  emit('SIGNED_OUT');
}

const ok = <T>(data: T) => Promise.resolve({ data, error: null });

export const supabase = {
  auth: {
    getSession: jest.fn(() => ok({ session: currentSession })),
    onAuthStateChange: jest.fn((listener: Listener) => {
      listeners.add(listener);
      return { data: { subscription: { unsubscribe: () => listeners.delete(listener) } } };
    }),
    signOut: jest.fn(() => {
      clearTestSession();
      return Promise.resolve({ error: null });
    }),
    signInWithPassword: jest.fn(() => ok({ session: signInTestUser(), user: testSession().user })),
    signUp: jest.fn(() => ok({ session: null, user: testSession().user })),
    resetPasswordForEmail: jest.fn(() => ok({})),
    updateUser: jest.fn(() => ok({ user: testSession().user })),
    exchangeCodeForSession: jest.fn(() => ok({ session: signInTestUser(), user: testSession().user })),
    setSession: jest.fn(() => ok({ session: signInTestUser(), user: testSession().user })),
    verifyOtp: jest.fn(() => ok({ session: signInTestUser(), user: testSession().user })),
  },
};

/** Called after every test: no session, no listeners, fresh call history. */
export function resetTestSession(): void {
  currentSession = null;
  listeners.clear();
  Object.values(supabase.auth).forEach((mock) => mock.mockClear());
}
