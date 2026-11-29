import { createAuthRedirectUrl } from '@/services/auth-redirect';

describe('createAuthRedirectUrl', () => {
  it('points the e-mail link back to the app callback with the flow', () => {
    expect(createAuthRedirectUrl('signup')).toBe('reelix://auth/callback?flow=signup');
    expect(createAuthRedirectUrl('recovery')).toBe('reelix://auth/callback?flow=recovery&type=recovery');
  });
});
